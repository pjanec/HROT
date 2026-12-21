using System.Numerics;
using System.Runtime.InteropServices;
using Fdp.Core;

namespace Fdp.Toolkit.Motion
{
    /// <summary>
    /// ⭐⭐ CE-2509 (docs/designs/training/DESIGN_Drone_Operator_Training.md §13.10, MF-3) — an aircraft's PHYSICAL condition, decided by its BRAIN and applied by the motion model on
    /// the MUSCLE (<c>RotorcraftModel.AirframeOf</c>, the one place the model takes it): the share of its thrust it still has (× top speed, climb and acceleration; below 1 it also
    /// SINKS), a yaw it drifts by and a gust on top of the wind. ⭐ The muscle knows no malfunction (marksmanship §26, 🔒 user: the muscle is "dumb") — the drone's pilot turns its
    /// motor-failure / wind-gust rows into this (<c>DroneMalfunctions</c>); any later cause (a hit rotor) writes the same component. Absent ⇒ a healthy airframe.
    /// Unmanaged (24 B), recorded, the BRAIN group, topic <c>dtAirframeCondition</c> 261 (on change); written on change and added WITH its value.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    [ComponentId(GlobalComponentIds.AirframeCondition)]
    [DataPolicy(DataPolicy.NoScenario)]
    public struct AirframeCondition
    {
        /// <summary>0 … 1 — the share of its thrust it still has (1 = healthy).</summary>
        public float ThrustFactor;
        /// <summary>°/s it yaws by on its own (a failed motor's torque).</summary>
        public float YawDriftDegS;
        /// <summary>A gust on top of the wind (m/s, X east, Y north).</summary>
        public Vector2 GustMps;
        /// <summary>⭐ <c>CE-13077</c> — 1: its own radio has failed (a <c>drone.link-loss</c> row) — the motion node's radio model (<see cref="RadioLinks"/>) reads it, never the row.</summary>
        public byte RadioFault;
        /// <summary>⭐ <c>CE-13077</c> — 1: its GPS receiver sees no satellites (a <c>drone.gps-loss</c> row).</summary>
        public byte GpsLost;
        /// <summary>⭐ <c>CE-13077</c> (R-4) — the battery's drain multiplier (a <c>drone.fast-drain</c> row's severity; 1 = healthy) — the motion node's battery reads it.</summary>
        public float DrainFactor;

        /// <summary>A healthy airframe.</summary>
        public static AirframeCondition Healthy => new() { ThrustFactor = 1f, DrainFactor = 1f };

        public readonly bool IsHealthy => ThrustFactor >= 1f && YawDriftDegS == 0f && GustMps == Vector2.Zero && RadioFault == 0 && GpsLost == 0 && DrainFactor == 1f;
    }
}
