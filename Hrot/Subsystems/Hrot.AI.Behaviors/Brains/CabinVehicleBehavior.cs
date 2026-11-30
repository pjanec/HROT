using System.Runtime.InteropServices;
using Fbt;
using Fbt.Compiler;
using Fbt.Kernel;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Behavior.Devices;
using Fdp.Toolkit.Navigation;
using Hrot.Map.Definitions.Behavior;

namespace Hrot.AI.Behaviors.Brains
{
    /// <summary>
    /// ⭐⭐⭐ CE-4748 (docs/designs/training/DESIGN_Training_Stations_And_Equipment.md §21 E-63, §19 TST-10) — <c>CabinVehicle</c>, the brain of a TRAINING CABIN's vehicle:
    /// it is driven THROUGH its driver-station device, never possessed (a POSSESSED vehicle runs <c>OperatorControl</c> instead — Riding, the game's FPS drive).
    /// Each tick: its DRIVER DEVICE is the device mounted in one of its own stations that carries a <see cref="DriveControl"/> (its own passenger list — no other
    /// entity's list is read); that command is a declared tick-start read (<c>BrainReads</c>). While the device is OPERATED its axes become this vehicle's own
    /// <see cref="ManualDrive"/> (throttle → <c>Forward</c>, steer, brake, gear); otherwise the drive is neutral and the vehicle coasts to a stop. The motion
    /// request is <see cref="NavigationMode.Manual"/> (as <c>OperatorControl</c> / <c>RemotePilot</c>).
    /// <para>⭐ "Only the driver drives" holds by construction: the gunner position operates a DIFFERENT device (the laser designator) at another station, and
    /// nothing reads it here. ⭐ Parallel (R-4212): it writes ONLY its own entity. ⭐ 0 B per steady tick.</para>
    /// </summary>
    public static class CabinVehicleBehavior
    {
        [StructLayout(LayoutKind.Sequential)]
        public struct CabinParams { public byte Reserved; }

        [StructLayout(LayoutKind.Sequential)]
        public struct Blackboard { public CabinParams Cabin; }

        [BehaviorResolver(BehaviorNames.CabinVehicle)]
        public static void Resolve(in NoParams authored, ref Blackboard block, EntityRepository world, Entity self) => block = default;

        // ⭐ offered to a vehicle with stations only (Requires CarrierStations)
        [Behavior(BehaviorNames.CabinVehicle, Params = typeof(NoParams), Requires = new[] { typeof(CarrierStations) },
                  Description = "Driven by a trainee through the driver controls in one of its stations (a training cabin): never possessed.")]
        [BTreeDefinition(BehaviorNames.CabinVehicle, Curated = true, Group = "Library/Orders", ParamsType = typeof(Blackboard))]
        public static BTreeBuilder<Blackboard, BTreeContext> BuildTree()
            => new BTreeBuilder<Blackboard, BTreeContext>()
                .Action(bb => bb.Cabin, Drive);

        /// <summary>One tick (see the class summary). Never ends: Running.</summary>
        [SharedAiAction]
        public static NodeStatus Drive(ref CabinParams p, Entity self, EntityRepository world)
        {
            var device = DriverDevices.Of(world, self);   // the ONE lookup (shared with the possession system's Manual rule)
            var drive = default(ManualDrive);
            if (!device.IsNull)
            {
                ref readonly var dc = ref world.GetComponentRO<DriveControl>(device);
                if (dc.Operated != 0)
                    drive = new ManualDrive { Forward = dc.Throttle, Steer = dc.Steer, Brake = dc.Brake, Gear = dc.Gear };
            }
            WriteDrive(world, self, in drive);
            return NodeStatus.Running;
        }

        /// <summary>Its own drive and the Manual motion mode (as <c>RemotePilotBehavior</c>): written on change, added WITH its value.</summary>
        private static void WriteDrive(EntityRepository world, Entity self, in ManualDrive drive)
        {
            if (world.IsComponentTypeRegistered<NavigationIntent>())
            {
                if (!world.HasComponent<NavigationIntent>(self)) world.AddComponent(self, new NavigationIntent { Mode = NavigationMode.Manual });
                else if (world.GetComponentRO<NavigationIntent>(self).Mode != NavigationMode.Manual)
                {
                    ref var intent = ref world.GetComponentRW<NavigationIntent>(self);
                    intent.Mode = NavigationMode.Manual;
                    intent.TargetSpeed = 0f;
                    unchecked { intent.IntentId++; }
                }
            }
            if (!world.IsComponentTypeRegistered<ManualDrive>()) return;
            if (world.HasComponent<ManualDrive>(self))
            {
                ref readonly var now = ref world.GetComponentRO<ManualDrive>(self);
                if (now.Forward == drive.Forward && now.Steer == drive.Steer && now.Brake == drive.Brake && now.Gear == drive.Gear) return;
                world.SetComponent(self, drive);
            }
            else world.AddComponent(self, drive);
        }
    }
}
