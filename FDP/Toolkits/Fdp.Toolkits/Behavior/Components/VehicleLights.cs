using System.Runtime.InteropServices;
using Fdp.Core;

namespace Fdp.Toolkit.Behavior.Components
{
    /// <summary>⭐ <c>CE-4670</c> (VA-3) — the crew's light discipline: what the light rule may switch on.</summary>
    public enum LightDiscipline : byte
    {
        /// <summary>Road lights when dark, an aircraft's nav and anti-collision lights while its engine runs.</summary>
        Normal = 0,
        /// <summary>Only the convoy (blackout-drive) marker when dark; an aircraft keeps nav and anti-collision.</summary>
        Convoy = 1,
        /// <summary>Nothing lit.</summary>
        Blackout = 2,
        /// <summary>Switched off (parked, no crew decision).</summary>
        Off = 3,
    }

    /// <summary>
    /// ⭐⭐ <c>CE-4670</c> (VA-S3, VA-3; docs/designs/vehicle-appearance/DESIGN_Vehicle_Appearance_State.md §4) — a vehicle's or aircraft's lights: <see cref="OnMask"/>
    /// (bit i = light group i of its type, <c>VehicleLightsCatalog</c> order), the crew's <see cref="Discipline"/>, the time the mask last changed, and a searchlight's
    /// aim. Written by the vehicle's BRAIN group owner (<c>LightRuleSystem</c>: discipline × darkness × engine); ⛔ brake lights are never stored (derived from
    /// deceleration by a reader). Replicated (<c>dtVehicleLights</c> 244), recorded; ⭐ SAVED — an authored discipline (a convoy blacked out) is scenario data.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    [ComponentId(GlobalComponentIds.VehicleLights)]
    [DataPolicy(DataPolicy.Default)]
    public struct VehicleLights
    {
        /// <summary>Bit i = light group i is on.</summary>
        public uint OnMask;

        /// <summary>The crew's light discipline (authored, or ⏳ an SOP / order).</summary>
        public LightDiscipline Discipline;

        /// <summary>Sim time (s) the mask last changed.</summary>
        public double Since;

        /// <summary>A searchlight's azimuth / elevation relative to the hull (rad; azimuth to the LEFT, elevation up). ⭐ <c>CE-13411</c> — written by the crew's brain (<see cref="Searchlights"/>).</summary>
        public float SearchAz, SearchEl;

        /// <summary>⭐ <c>CE-13297</c> (§6g) — an emergency vehicle's beacon and siren: <see cref="BeaconBit"/> lit, <see cref="SirenBit"/> sounding (both decided by
        /// <c>LightRuleSystem</c>), <see cref="BeaconSwitchBit"/> the crew's switch (a request; kept while the vehicle is not driving with priority). 0 for any
        /// other type. APPENDED: nothing before it moves.</summary>
        public byte Emergency;

        /// <summary>⭐ <c>CE-3936</c> — since when (sim s) a responding car that has stopped mid-drive has kept its siren (0 = not holding): a stop of
        /// <c>LightRuleSystem.SirenQuietAfterSeconds</c> or more is being stuck, and the siren goes quiet. The owner's bookkeeping — ⛔ not on the wire. APPENDED.</summary>
        public double SirenHeldSince;

        public const byte BeaconBit = 1, SirenBit = 2, BeaconSwitchBit = 4;
        /// <summary>⭐ <c>CE-3936</c> — the crew's SIREN switch: a vehicle RESPONDING (<c>EmergencyRunBehavior.SetBeacon</c>) sounds its siren whenever it moves, a priority
        /// move or not; standing (stuck, on scene) it is beacon only. A crew's manual beacon (<see cref="BeaconSwitchBit"/> alone) stays silent. APPENDED bit.</summary>
        public const byte SirenSwitchBit = 8;

        /// <summary>The beacon is lit.</summary>
        public readonly bool Beacon => (Emergency & BeaconBit) != 0;

        /// <summary>The siren sounds.</summary>
        public readonly bool Siren => (Emergency & SirenBit) != 0;

        /// <summary>True when light group <paramref name="i"/> is on.</summary>
        public readonly bool IsOn(int i) => (uint)i < 32 && (OnMask & (1u << i)) != 0;
    }
}
