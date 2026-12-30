using Fdp.Core;
using System.Runtime.InteropServices;

namespace Hrot.Map.Common.Components
{
    /// <summary>
    /// ⭐⭐ <c>CE-13316</c> (drone, <c>2026-12-30</c>; 📄 docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md §24.6) — WHAT A STATION'S LAUNCHED
    /// VEHICLES DO once they are out: the behaviour given to the strike GROUP through the launch's existing <c>play</c> seam
    /// (<c>DroneStrikeGroups.Launch</c> → <c>AssignBehaviorEvent</c>), empty for the old behaviour (none — the operator orders them).
    /// <para>⚠ <b>Why a component and not a field of the behaviour's block.</b> Under the parallel rule (R-4212) a station's launch is a FOLLOW-UP
    /// (<c>ParallelReadCheck.Defers</c> is true inside the brains' phase), and a follow-up carries only <c>(int, long)</c> — no room for a name.
    /// 📐 Behaviour blackboards are not readable as components, so the follow-up has no other way back to the authored params. The resolver, which
    /// does hold <c>world</c> and <c>self</c>, writes this; the follow-up reads it.</para>
    /// <para>⭐ Authoring-only and derivable from the behaviour's params ⇒ <see cref="DataPolicy.NoScenario"/>: it costs nothing in replay.</para>
    /// </summary>
    [ComponentId(GlobalComponentIds.StationLaunchPlan)]
    [DataPolicy(DataPolicy.NoScenario)]
    [StructLayout(LayoutKind.Sequential)]
    public struct StationLaunchPlan
    {
        /// <summary>The behaviour given to the launched GROUP (e.g. <c>CityPatrol</c>); empty = none, the operator orders them.</summary>
        public FixedString64 OnLaunch;
    }
}
