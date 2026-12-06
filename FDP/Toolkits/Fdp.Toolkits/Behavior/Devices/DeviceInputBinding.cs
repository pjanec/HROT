using System.Runtime.InteropServices;
using Fdp.Core;

namespace Fdp.Toolkit.Behavior.Devices
{
    /// <summary>
    /// ⭐ CE-4737 (training stations §19 TST-16, I10) — which PHYSICAL replica feeds a device and whether it is HEARD: written by the device tick's serial pre-pass on
    /// the device itself (its own entity, its own node), from the sources of the input events it merged, and only when it CHANGES ⇒ recorded rarely. Present only on a
    /// device that serves a replica (<see cref="ReplicaOf"/>); every other device is untouched.
    /// <para>⚠ <see cref="Source"/> is the highest-priority source heard within <see cref="DeviceInputMerge.SignalSeconds"/> (wall) — a live source re-sends its state at
    /// least once per heal (<see cref="DeviceInputEncoder.HealSeconds"/>), so a quiet but live replica stays heard.</para>
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    [ComponentId(GlobalComponentIds.DeviceInputBinding)]
    [DataPolicy(DataPolicy.NoScenario)]
    public struct DeviceInputBinding
    {
        /// <summary>The replica the device serves (its <see cref="ReplicaOf"/>).</summary>
        public FixedString32 ReplicaId;
        /// <summary>The highest-priority source heard lately; meaningful only while <see cref="Heard"/> is set.</summary>
        public DeviceInputSource Source;
        /// <summary>1 = some source was heard lately · 0 = none.</summary>
        public byte Heard;
        /// <summary>1 = the replica's feed (a Replica or Tracker source) is heard · 0 = <i>no signal</i> — the HUD says so, and the station reports <c>ReplicaLost</c>.</summary>
        public byte Signal;

        /// <summary>True when the replica's feed is not heard (the HUD's <i>no signal</i>).</summary>
        public readonly bool NoSignal => Signal == 0;
    }
}
