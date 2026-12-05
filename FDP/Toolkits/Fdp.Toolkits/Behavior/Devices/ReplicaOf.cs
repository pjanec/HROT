using System.Runtime.InteropServices;
using Fdp.Core;

namespace Fdp.Toolkit.Behavior.Devices
{
    /// <summary>
    /// ⭐ CE-4734 (training stations §11 E-31, §19 TST-3) — which PHYSICAL replica a device serves (<c>replicas.json</c>'s id, "R-0417"): written by the deploy
    /// server in the device's CREATION components (its final value), so the replay and the debrief can say which replica fired. Unmanaged, recorded.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    [ComponentId(GlobalComponentIds.ReplicaOf)]
    [DataPolicy(DataPolicy.NoScenario)]
    public struct ReplicaOf
    {
        public FixedString32 ReplicaId;
    }
}
