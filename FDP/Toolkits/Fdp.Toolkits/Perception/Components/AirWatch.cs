using System.Runtime.InteropServices;
using Fdp.Core;

namespace Fdp.Toolkit.Perception.Components
{
    /// <summary>
    /// ⭐⭐ <c>CE-13030</c> (D-16; docs/designs/modern-front/DESIGN_Drone_War_Behaviours.md §6.2a) — a soldier's "I am watching the sky" mark, written
    /// by his brain on HIMSELF. The perception node reads it on the observer: an AIRCRAFT target's acquisition dwell is multiplied by
    /// <see cref="Sensors.Acquisition.AirWatchDwellFactor"/>. Unmanaged, recorded; Brain group, replicated (<c>dtAirWatch</c>).
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    [ComponentId(GlobalComponentIds.AirWatch)]
    [DataPolicy(DataPolicy.NoScenario)]
    public struct AirWatch
    {
        /// <summary>Non-zero while he is the watcher.</summary>
        public byte On;
    }
}
