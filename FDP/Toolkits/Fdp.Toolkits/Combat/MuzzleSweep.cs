using System.Runtime.InteropServices;
using Fdp.Core;

namespace Fdp.Toolkit.Combat
{
    /// <summary>
    /// ⭐⭐ CE-4810 G-4b (docs/designs/training/DESIGN_Marksmanship_Training.md §28 G4b-4; training design §13 "seconds his aim line swept a friendly") — MUZZLE SAFETY on the trainee: <see cref="Seconds"/> his rifle's bore line lay within
    /// <see cref="EngagementFigureSystem.SweepRadiusM"/> of a FRIENDLY man's torso centre within <see cref="EngagementFigureSystem.SweepRangeM"/> (ANY selector position — muzzle discipline does not depend on the lever),
    /// <see cref="Count"/> separate sweeps, <see cref="Sweeping"/> now. Written ONLY by <c>EngagementFigureSystem.SampleMuzzle</c> (serial, brain), read by the <c>MuzzleSafety</c> measure — one writer, a pure reader.
    /// Unmanaged, recorded; created WITH its first value on the trainee (the parallel rule).
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    [ComponentId(GlobalComponentIds.MuzzleSweep)]
    [DataPolicy(DataPolicy.NoScenario)]
    public struct MuzzleSweep
    {
        /// <summary>Sim seconds the bore lay on a friendly, summed over the run.</summary>
        public float Seconds;
        /// <summary>How many separate sweeps (a sweep = the bore comes onto a friendly after not being on one).</summary>
        public int Count;
        /// <summary>1 while the bore lies on a friendly now.</summary>
        public byte Sweeping;
    }
}
