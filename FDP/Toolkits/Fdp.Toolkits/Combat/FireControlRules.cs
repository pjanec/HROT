using Fdp.Core;

namespace Fdp.Toolkit.Combat
{
    /// <summary>
    /// ⭐⭐ FC-7 / FC-6 (CE-4824 / CE-4825; docs/designs/training/DESIGN_Fire_Control_Training.md §7a F7-3) — the ONE copy of the fire-control GRADING rules, shared by the measures
    /// (<c>Hrot.AI.Behaviors</c> <c>FireControlEvidence</c> / <c>EngagementEvidence</c>) and the debrief (<c>Hrot.Presentation</c>, which cannot reference the behaviours assembly). Pure, allocation-free.
    /// ⚠ Not the AI's burst planner (<see cref="FireBursts"/>) nor the mount's heat bookkeeping (<c>WeaponAmmoMirrorSystem.BurstGapSeconds</c>): this is how a TRAINEE's rounds are judged.
    /// </summary>
    public static class FireControlRules
    {
        /// <summary>FC-7 — rounds of one weapon at one figure less than this many seconds apart are one burst (an authored constant).</summary>
        public const double BurstGapSeconds = 0.4;

        /// <summary>Is the weapon of shot b the weapon of shot a — the same entity, or (a copy that did not resolve) the same origin network id; two unresolved, un-netted shooters count as one.</summary>
        public static bool SameWeapon(Entity a, int aNet, Entity b, int bNet)
            => (!a.IsNull && a == b) || (aNet != 0 && aNet == bNet) || (a.IsNull && b.IsNull && aNet == 0 && bNet == 0);

        /// <summary>FC-7 — does a round fired at <paramref name="at"/> open a NEW burst after the previous round at the same figure (<paramref name="prevAt"/>; NaN = none)? Records are oldest first.</summary>
        public static bool OpensBurst(double prevAt, double at, bool sameWeapon)
            => double.IsNaN(prevAt) || at - prevAt >= BurstGapSeconds || !sameWeapon;

        /// <summary>FC-6 — the share (0…1) of a CLOSED exposure window [<paramref name="from"/>, <paramref name="to"/>] used before the first hit in it (<paramref name="firstHitAt"/>; NaN = no hit ⇒ 1).</summary>
        public static double WindowUsed(double from, double to, double firstHitAt)
        {
            if (double.IsNaN(firstHitAt)) return 1d;
            double len = to - from;
            return len > 1e-9 ? (firstHitAt - from) / len : 0d;
        }
    }
}
