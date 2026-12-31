using System.Numerics;
using System.Runtime.InteropServices;
using Fdp.Core;

namespace Hrot.Map.Common.Components
{
    /// <summary>⭐ <c>CE-13384</c> — what kind of crime a man is doing (📄 docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md §14).</summary>
    public enum CrimeActKind : byte
    {
        /// <summary>No act (IDL scopes enum members per file, so each enum's zero has its own name).</summary>
        NoCrime = 0,
        /// <summary>He takes a parked car that is not his.</summary>
        CarTheft = 1,
        /// <summary>He forces a locked door.</summary>
        BreakIn = 2,
        /// <summary>He takes a bag from a man who gave it up (hands up, or down).</summary>
        Mugging = 3,
    }

    /// <summary>
    /// ⭐⭐ <c>CE-13384</c> (S6 §8, §14) — A CRIME A MAN IS DOING, MARKED ON HIM: what it is, where, and until when it can be seen. A witness asks what he
    /// can see near him (<c>CrimeActs.SeenBy</c>, the noticing fence: no new perception system), so the act is never TOLD to anyone.
    /// <para>⭐ Unmanaged and small (CLAUDE.md "NEW COMPONENTS"): recorded as bytes, so a replay shows the act.</para>
    /// <para>⭐ Parallel (R-4212): written only by the man doing it, in his own brain; a witness reads it from the last tick's view (declared in <c>AiBrainReads</c>).</para>
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    [ComponentId(GlobalComponentIds.CrimeAct)]
    [DataPolicy(DataPolicy.NoScenario)]   // an act happens at run time, never authored
    public struct CrimeAct
    {
        /// <summary>Where it is done (the car, the door, the man robbed).</summary>
        public Vector3 At;
        /// <summary>Until when it can be seen (sim seconds).</summary>
        public SimInstant Until;
        public CrimeActKind Kind;
    }
}
