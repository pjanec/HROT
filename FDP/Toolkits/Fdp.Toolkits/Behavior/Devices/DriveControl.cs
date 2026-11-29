using System.Runtime.InteropServices;
using Fdp.Core;

namespace Fdp.Toolkit.Behavior.Devices
{
    /// <summary>
    /// ⭐⭐ CE-4748 (docs/designs/training/DESIGN_Training_Stations_And_Equipment.md §21 E-63) — THE DRIVER DEVICE's COMMAND, written by its own logic
    /// (<c>DriverControlsBehavior</c>) ON ITSELF and READ by the cabin vehicle's own brain (<c>CabinVehicle</c>, a declared tick-start read): the vehicle is
    /// driven THROUGH the device, the drone station's shape (D-104). <see cref="Throttle"/> ∈ [−1, 1] (a pedal sends 0…1; a keyboard's back key, negative, brakes
    /// then reverses in <see cref="Gear"/> D as <c>ManualDrive</c> does), <see cref="Steer"/> ∈ [−1, 1] (+ left), <see cref="Brake"/> / <see cref="Clutch"/>
    /// ∈ [0, 1], <see cref="Gear"/> in <c>ManualDrive.Gear</c>'s meaning. <see cref="Operated"/> = 1 while a station operates the device — only then does the
    /// vehicle drive from it. Unmanaged, recorded; not authored.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    [ComponentId(GlobalComponentIds.DriveControl)]
    [DataPolicy(DataPolicy.NoScenario)]
    public struct DriveControl
    {
        public float Throttle, Steer, Brake, Clutch;
        public sbyte Gear;
        /// <summary>1 = the engine runs (ENGINE toggles it; a fresh device's engine runs).</summary>
        public byte Engine;
        /// <summary>1 = the lights are on (LIGHTS toggles; the vehicle acts on it in a later item, E-66).</summary>
        public byte Lights;
        /// <summary>1 while HORN is held.</summary>
        public byte Horn;
        /// <summary>1 while a station operates the device (its <c>PossessedBy {Operated}</c> row).</summary>
        public byte Operated;
    }

    /// <summary>⭐ CE-4748 (§21 E-63) — the ONE answer to "which device drives this vehicle?" (the cabin brain and the possession system's Manual rule both ask it).</summary>
    public static class DriverDevices
    {
        /// <summary>The driver device mounted in one of <paramref name="vehicle"/>'s own stations — the first station occupant carrying a <see cref="DriveControl"/> — or null.
        /// Reads only the vehicle's own station list and the occupants' presence (a declared read of <see cref="DriveControl"/>). 0 B.</summary>
        public static Entity Of(EntityRepository world, Entity vehicle)
        {
            if (!world.IsComponentTypeRegistered<DriveControl>() || !world.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Components.CarrierStations>()
                || !world.HasComponent<Fdp.Toolkit.Behavior.Components.CarrierStations>(vehicle) || !world.HasComponent<Fdp.Toolkit.Behavior.Components.PassengerBuffer>(vehicle)) return Entity.Null;
            ref readonly var stations = ref world.GetComponentRO<Fdp.Toolkit.Behavior.Components.CarrierStations>(vehicle);
            ref readonly var seats = ref world.GetComponentRO<Fdp.Toolkit.Behavior.Components.PassengerBuffer>(vehicle);
            for (int i = 0; i < Fdp.Toolkit.Behavior.Components.PassengerBuffer.Capacity; i++)
            {
                if (!stations.IsStation(i)) continue;
                var e = seats.Passengers[i];
                if (!e.IsNull && world.IsAlive(e) && world.HasComponent<DriveControl>(e)) return e;
            }
            return Entity.Null;
        }
    }

    /// <summary>⭐ CE-4748 (§21 E-64) — the driver device's GEAR switch: its positions in order, and the <c>ManualDrive.Gear</c> each means.</summary>
    public static class DriveGears
    {
        /// <summary>Position 0 = D (the automatic drive — a fresh device drives forward on throttle), then R · N · 1 · 2 · 3.</summary>
        public const int Positions = 6;

        /// <summary>The labels of the positions, in order (the HUD and the hardware map name them).</summary>
        public static readonly string[] Labels = { "D", "R", "N", "1", "2", "3" };

        /// <summary>The <c>ManualDrive.Gear</c> of switch position <paramref name="position"/> (an unknown position ⇒ N).</summary>
        public static sbyte GearOf(int position) => position switch
        {
            0 => 0,      // D — ManualDrive.GearAuto
            1 => -1,     // R — ManualDrive.GearReverse
            2 => -2,     // N — ManualDrive.GearNeutral
            3 => 1, 4 => 2, 5 => 3,
            _ => -2,
        };

        /// <summary>The switch position of a <c>ManualDrive.Gear</c> value — <see cref="GearOf"/>'s inverse (the HUD's gear strip); an unknown gear ⇒ N (2).</summary>
        public static int PositionOf(sbyte gear) => gear switch { 0 => 0, -1 => 1, -2 => 2, 1 => 3, 2 => 4, 3 => 5, _ => 2 };

        /// <summary>The label of a <c>ManualDrive.Gear</c> value.</summary>
        public static string LabelOf(sbyte gear) => gear switch { 0 => "D", -1 => "R", -2 => "N", 1 => "1", 2 => "2", 3 => "3", _ => "?" };
    }
}
