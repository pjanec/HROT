using System.Runtime.InteropServices;
using Fdp.Core;

namespace Hrot.Map.Common.Components
{
    /// <summary>
    /// ⭐⭐ <c>CE-13319</c> (PD-4, PD-6; 📄 docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md §22.1d) — A POLICE CORDON'S RESULT,
    /// on the commander running <c>SecureScene</c>: how many posts its plan has, how many are held, and whether the scene is SECURE.
    ///
    /// <para>⭐ <b>Why a component and not the behaviour's blackboard.</b> A blackboard is not in the entity dump, so no <c>checks.json</c> row
    /// could judge "scene secure" — and R-4277 says the MACHINE decides whether a feature works. It is also unreadable from another node, and
    /// §18.1 puts the incident picture on the dispatch HQ.</para>
    ///
    /// <para>⭐ <b>One producer.</b> Only the commander's own <c>SecureScene</c> writes it, on its OWN entity (so the parallel rule holds by
    /// construction). The HQ's incident (an <c>IncidentBook</c> slot, CE-13315 / CE-13432) reads THIS when it lands — ⛔ a second "scene secure" is never written.</para>
    ///
    /// <para>⭐ Unmanaged and fixed-size (the NEW COMPONENTS rule), and it changes only when a post changes hands — a handful of times per
    /// cordon, so recording it costs nothing.</para>
    ///
    /// <para>⭐ <b>It lives in <c>Hrot.Core</c>, not beside the behaviour that writes it</b> (<c>2026-12-29</c>, CE-13320): three different layers
    /// READ it — the traffic pack's cordon closure (<c>Hrot.Traffic</c>), behaviors' dispatch HQ, and a scenario's <c>checks.json</c> — and
    /// <c>Hrot.Traffic</c> cannot see the behaviours assembly. ⛔ One producer, many readers, and the home is the lowest layer that serves them.</para>
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    [ComponentId(GlobalComponentIds.CordonState)]
    [DataPolicy(DataPolicy.NoScenario)]   // the cordon is planned at run time, never authored
    public struct CordonState
    {
        /// <summary>How many posts the plan holds (road crossings + the gap fill).</summary>
        public byte Posts;

        /// <summary>How many of them a man is standing on and holding.</summary>
        public byte Held;

        /// <summary>1 once EVERY post is held (PD-6) — the scene is secure. Falls back to 0 when a post falls free.</summary>
        public byte Secure;

        /// <summary>⭐ 1 = the node answered that it has NO road graph, so the cordon plans NOTHING rather than ringing the circle out of
        /// ignorance. ⛔ Distinct from "no road crosses the ring", which is open ground and a real answer.</summary>
        public byte NoRoadGraph;

        /// <summary>The outer ring's radius (m) — what the posts stand on.</summary>
        public float Outer;

        /// <summary>Where the incident is: the centre of both rings.</summary>
        public WorldPoint Scene;
    }
}
