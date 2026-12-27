using Fdp.Core;

namespace Fdp.Toolkit.Motion
{
    /// <summary>
    /// ⭐⭐ <c>CE-13022</c> (DESIGN_FPV_Drone §5f, D-3 / R-4403) — the scenario's FIBRE-OPTIC SHARE: the fraction of its drones that are guided by an optical
    /// fibre (a jammer cannot down them); the rest are radio-guided (a jammer bubble does). On the World Environment (<c>header.world.FibreOpticShare</c>),
    /// unmanaged, recorded, saved. <b>Absent ⇒ 1.0</b> (the user's A-6 ruling, now data); clamped 0–1. Which drone is which is a fixed hash of its
    /// <c>EntityGuid</c> (<see cref="DroneJamming.IsFibre"/>) — the same on every node and run.
    /// </summary>
    [DataPolicy(DataPolicy.Default)]   // world state: recorded, saved (on the World Environment — its design, CE-13022) — K-11
    [ComponentId(GlobalComponentIds.FibreOpticShare)]
    public struct FibreOpticShare
    {
        /// <summary>0 = every drone is radio-guided · 1 = every drone is fibre-guided.</summary>
        public float Share;

        /// <summary>
        /// ⭐ <c>CE-13044</c> (Trench_Fighting §11 U-1, R-4415) — the scenario's jammers are DECONFLICTED: 1 = a jammer spares its own side's radio drones (a scheduled
        /// window, for simpler scenarios); 0 (absent) = it downs EVERY radio drone in its bubble, its own side's too (the research, L76 / L167). On the same World
        /// Environment component (<c>header.world.FibreOpticShare.Deconflicted</c>): the scenario's EW settings, one place.
        /// </summary>
        public byte Deconflicted;
    }
}
