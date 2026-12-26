using System.Runtime.InteropServices;
using Fdp.Core;

namespace Fdp.Toolkit.Motion
{
    /// <summary>
    /// ⭐⭐ <c>CE-13096</c> (📄 docs/designs/naval/DESIGN_Water_And_Boats.md §9f, NV-10) — a hull's WATER: <see cref="Flooding"/> 0 (dry) … 1 (full — it goes down), and
    /// <see cref="Settled"/>, how far it now rides below its water line (lower as it floods; to the bed once full). Written only by the naval mover on the hull's
    /// owner; recorded (replay re-poses the hull from it), replicated since CE-19010 (<c>dtHullState</c>, the Muscle → every node): a submarine's brain knows its depth from it.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    [ComponentId(GlobalComponentIds.HullFlooding)]
    [DataPolicy(DataPolicy.NoScenario)]
    public struct HullFlooding
    {
        /// <summary>0 … 1 — the share of the hull full of water.</summary>
        public float Flooding;
        /// <summary>How far below its water line the hull rides now (m).</summary>
        public float Settled;
        /// <summary>⭐ <c>CE-19010</c> — a submarine: how deep it is (m, the axis below its surfaced place) and how fast it is going down (m/s). 0 for every other hull.</summary>
        public float DepthM, SinkingMps;
    }
}
