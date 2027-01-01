using Fdp.Core;

namespace Fdp.Toolkit.Combat.Components
{
    /// <summary>
    /// ⭐⭐ <c>CE-14042</c> (aero, 2026-12-29; 📄 docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md §21.7b) — THE CASUALTY A MEDIC
    /// HAS TAKEN. ⛔ Without it two medics walk to the same man while another bleeds — measured in <c>ir-medics-treat</c>, where both
    /// paramedics took the top of the same triage answer.
    ///
    /// <para>⭐ The <c>CoverClaim</c> pattern (<c>PeekAndFireNodes.ClaimedByAFriend</c>): the claim lives on the CLAIMER, never on the man
    /// claimed — so a medic who dies, is interrupted or walks away takes it with him, and <see cref="Until"/> expires it anyway. ⭐ It is also
    /// what makes the claim a SELF-write, which the parallel rule allows.</para>
    ///
    /// <para>⭐ Unmanaged and small: it is recorded, so it holds no string and no reference (CLAUDE.md "NEW COMPONENTS").</para>
    /// </summary>
    [ComponentId(GlobalComponentIds.CasualtyClaim)]
    [DataPolicy(DataPolicy.NoScenario)]   // recorded with the world, never saved in a scenario: as CoverClaim
    public struct CasualtyClaim
    {
        /// <summary>The casualty's packed entity value; 0 = none.</summary>
        public long Casualty;

        /// <summary>Sim time the claim lapses at — ⛔ so a medic who never arrives does not reserve a man for ever.</summary>
        public double Until;

        /// <summary>Sim time it was made, for the tie-break when two medics claim in the same tick.</summary>
        public double Since;

        /// <summary>⭐ <c>CE-15056</c> — the ambulance the medic told him to get into (a hurt man who can walk goes there himself); Null = he is only coming to him, or treating him. Appended.
        /// The casualty's own brain reads it (<c>CivilianBehavior.Casualty</c>): claimed, he stays where he is; told, he walks to it and takes a seat.</summary>
        public Fdp.Core.Entity Boards;
    }
}
