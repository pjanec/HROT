using System.Numerics;
using System.Runtime.InteropServices;
using Fdp.Core;

namespace Fdp.Toolkit.Terrain
{
    /// <summary>
    /// ⭐⭐ <c>CE-3922</c> (R-2037, R-4405; 📄 docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md §19.2) — the surface under a station's roof pad, as the MUSCLE (where the
    /// terrain is) resolved it: the brain's one view of the roof — it never reads the terrain. Written only by <see cref="StationPadSystem"/>, replicated (<c>dtStationPad</c>) and
    /// recorded, not saved (derived). Absent, or <see cref="Raised"/> 0 ⇒ the pad stands at the type's height. Changes only when the pad or the terrain does.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    [ComponentId(GlobalComponentIds.StationPadSurface)]
    [DataPolicy(DataPolicy.NoScenario)]
    public struct StationPadSurface
    {
        /// <summary>The pad point it was resolved for: its ground position, at the station's height (world metres).</summary>
        public Vector3 At;
        /// <summary>The surface under <see cref="At"/>, searched from far above (world Z, m).</summary>
        public float SurfaceZ;
        /// <summary>1: something stands raised there (a roof); 0: bare ground.</summary>
        public byte Raised;
    }
}
