using System.Numerics;
using System.Runtime.InteropServices;
using Fdp.Core;

namespace Fdp.Toolkit.Motion
{
    /// <summary>
    /// ⭐⭐ <c>CE-13141</c> (📄 docs/designs/air-attack/DESIGN_Airfields_And_Runways.md §12a B2, AF-9, AF-18; R-4430) — an aircraft's HOME RUNWAY: the one it
    /// started at, or set in the scenario; where it goes home to land (CE-13142). NAMED by the runway's two threshold points in canonical order
    /// (<c>Fdp.Toolkit.Combat.Components.RunwayClaimKey</c>) — the same key the runway claim uses. Unmanaged and SAVED (a scenario authors it; a save mid-sortie
    /// keeps it); the parking spot is not stored: after a load the brain re-claims the spot it stands on (B2). Brain-local, not replicated (AF-14).
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    [DataPolicy(DataPolicy.Default)]   // world state: recorded, SAVED (a scenario authors it — its design, CE-13141) — K-11
    [ComponentId(GlobalComponentIds.HomeRunway)]
    public struct HomeRunway
    {
        /// <summary>The runway's thresholds, canonical order (x, then y).</summary>
        public Vector3 RunwayA, RunwayB;

        /// <summary>Whether a home runway is set (a default component names none).</summary>
        public readonly bool IsSet => RunwayA != RunwayB;
    }
}
