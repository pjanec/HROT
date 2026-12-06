using System;
using System.Runtime.InteropServices;
using Fbt;
using Fbt.Compiler;
using Fbt.Kernel;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Devices;
using Fdp.Toolkit.Behavior.Possession;
using Hrot.AI.Behaviors.Brains;   // the StatefulAction builder extension
using Hrot.Map.Definitions.Behavior;

namespace Hrot.AI.Behaviors.Devices.DriverControls
{
    /// <summary>⭐ CE-4748 — the DRIVER DEVICE's channels: its buttons, its switch and its axes, in the type's descriptor order (<c>NedTkbCatalog</c>, TKB 650).</summary>
    public static class DriverControlsChannels
    {
        public const int Count = 3;
        public const int Engine = 0, Lights = 1, Horn = 2;
        public const int SwitchGear = 0;
        public const int AxisSteer = 0, AxisThrottle = 1, AxisBrake = 2, AxisClutch = 3;
    }

    /// <summary>⭐ CE-4748 (training stations §21) — the driver device's own state, a <c>[UnitMemory]</c> struct on the DEVICE: the press tracker and the two toggles.</summary>
    [UnitMemory]
    [StructLayout(LayoutKind.Sequential)]
    public struct DriverControlsState
    {
        public DevicePressTracker Presses;
        /// <summary>1 = ENGINE pressed an odd number of times: the engine is OFF (a fresh device's engine runs).</summary>
        public byte EngineOff;
        public byte Lights;
    }

    /// <summary>
    /// ⭐⭐⭐ CE-4748 (docs/designs/training/DESIGN_Training_Stations_And_Equipment.md §21 E-63 / E-64) — THE DRIVER DEVICE's logic: ONE stateful action on the
    /// DEVICE entity, run every frame by the device tick. ① the presses (<see cref="DevicePressReader"/>): ENGINE and LIGHTS toggle (in pause too — the device's
    /// own state); HORN is the held level; ② the GEAR switch's position → <c>ManualDrive.Gear</c> (<see cref="DriveGears.GearOf"/>); ③ the axes (STEER · THROTTLE ·
    /// BRAKE · CLUTCH); ④ <see cref="DriveControl"/> ON ITSELF, written on change — with <see cref="DriveControl.Operated"/> = it has an operator row, and the
    /// drive axes zero while it has none (no input: the vehicle coasts) or its engine is off. The cabin vehicle's own brain reads it (<c>CabinVehicleBehavior</c>).
    /// <para>⭐ The parallel rule: it writes ONLY its own entity. ⭐ 0 B per steady tick.</para>
    /// </summary>
    public static class DriverControlsBehavior
    {
        [StructLayout(LayoutKind.Sequential)]
        public struct DriverControlsParams { public byte Reserved; }

        [StructLayout(LayoutKind.Sequential)]
        public struct DriverControlsWork
        {
            /// <summary>⛔ Reserved, always 0 — a device counts nothing per frame (S1e-3).</summary>
            public uint Ticks;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct DriverControlsBlackboard
        {
            public DriverControlsParams Params;
            public DriverControlsWork Work;
        }

        [BehaviorResolver(BehaviorNames.DeviceDriverControls)]
        public static void Resolve(in NoParams authored, ref DriverControlsBlackboard block, EntityRepository world, Entity self) => block = default;

        // ⛔ Offered to nothing but a device: Requires DeviceInfo (BehaviorFit's AND), so no unit's task picker lists it.
        [Behavior(BehaviorNames.DeviceDriverControls, Params = typeof(NoParams), Requires = new[] { typeof(DeviceInfo) },
                  Description = "A device's logic: the driver controls of a cabin vehicle (run by the device tick, never assigned).")]
        [BTreeDefinition(BehaviorNames.DeviceDriverControls, Curated = true, Group = "Library/Devices", ParamsType = typeof(DriverControlsBlackboard))]
        public static BTreeBuilder<DriverControlsBlackboard, BTreeContext> BuildTree()
            => new BTreeBuilder<DriverControlsBlackboard, BTreeContext>()
                .StatefulAction(bb => bb.Params, bb => bb.Work, Tick);

        /// <summary>One tick of the driver controls (see the class summary). Never ends: Running.</summary>
        [SharedAiAction]
        public static NodeStatus Tick(ref DriverControlsParams p, ref DriverControlsWork ws, Entity self, EntityRepository world)
        {
            ref var st = ref UnitMemory.Ref<DriverControlsState>(world, self);
            Span<int> moved = stackalloc int[DriverControlsChannels.Count];
            DevicePressReader.Read(world, self, ref st.Presses, moved);
            if ((moved[DriverControlsChannels.Engine] & 1) != 0) st.EngineOff = st.EngineOff == 0 ? (byte)1 : (byte)0;
            if ((moved[DriverControlsChannels.Lights] & 1) != 0) st.Lights = st.Lights == 0 ? (byte)1 : (byte)0;

            bool operated = world.IsComponentTypeRegistered<PossessedBy>() && world.HasComponent<PossessedBy>(self)
                            && world.GetComponentRO<PossessedBy>(self).Mode == PossessionMode.Operated;
            var next = new DriveControl { Engine = st.EngineOff == 0 ? (byte)1 : (byte)0, Lights = st.Lights, Operated = operated ? (byte)1 : (byte)0 };
            if (world.IsComponentTypeRegistered<DeviceInput>() && world.HasComponent<DeviceInput>(self))
            {
                ref readonly var c = ref world.GetComponentRO<DeviceInput>(self).Control;
                next.Gear = DriveGears.GearOf(c.Switches[DriverControlsChannels.SwitchGear]);
                next.Horn = (c.Held & (1 << DriverControlsChannels.Horn)) != 0 ? (byte)1 : (byte)0;
                next.Steer = Math.Clamp(c.Axes[DriverControlsChannels.AxisSteer], -1f, 1f);
                next.Brake = Math.Clamp(c.Axes[DriverControlsChannels.AxisBrake], 0f, 1f);
                next.Clutch = Math.Clamp(c.Axes[DriverControlsChannels.AxisClutch], 0f, 1f);
                next.Throttle = st.EngineOff == 0 ? Math.Clamp(c.Axes[DriverControlsChannels.AxisThrottle], -1f, 1f) : 0f;   // an engine that does not run pulls nothing
            }
            Write(world, self, in next);
            DeviceLooks.Follow(world, self, 0f);   // where it points (no optic): its mount's pose
            return NodeStatus.Running;
        }

        private static void Write(EntityRepository world, Entity self, in DriveControl next)
        {
            if (!world.IsComponentTypeRegistered<DriveControl>()) return;
            if (world.HasComponent<DriveControl>(self))
            {
                ref readonly var now = ref world.GetComponentRO<DriveControl>(self);
                if (now.Throttle == next.Throttle && now.Steer == next.Steer && now.Brake == next.Brake && now.Clutch == next.Clutch && now.Gear == next.Gear
                    && now.Engine == next.Engine && now.Lights == next.Lights && now.Horn == next.Horn && now.Operated == next.Operated) return;
                world.SetComponent(self, next);
            }
            else world.AddComponent(self, next);   // added WITH its value (the parallel rule)
        }
    }
}
