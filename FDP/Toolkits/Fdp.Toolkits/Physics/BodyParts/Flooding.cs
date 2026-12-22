using Fdp.Core;

namespace Fdp.Toolkit.Physics.BodyParts
{
    /// <summary>
    /// ⭐⭐ <c>CE-3790</c> (📄 docs/designs/naval/DESIGN_Vehicles_With_Decks.md §3d-1) — a boat founders by FLOODING, not by the sum of every round: a hole in a watercraft's HULL
    /// ABOVE its waterline lets no water in, so it costs the craft only <see cref="AboveWaterlineShare"/> of the round's damage; a hole at or below the waterline costs it whole.
    /// The parts inside (an engine, a fuel tank, a magazine — CE-3751) take their full dose — the PART's damage level, so an engine is knocked out — but wrecking a part floods
    /// nothing, so the craft's HEALTH takes only <see cref="InnerPartShare"/> of it (<c>HealthApplicationSystem</c>); a magazine that blows still ends it (its Catastrophic stage). The waterline is the craft's origin height
    /// (a watercraft floats with its origin on the water — the LCM's keel is 1.45 m below it). Pure; 0 B.
    /// 📐 Measured before: 30 rounds of 12.7 mm sank a ~60 t landing craft in ~2 s (`nv-lcm-engine-hit`).
    /// </summary>
    public static class Flooding
    {
        /// <summary>⚠ Design value — the structural share of a hit on a boat's hull above the water (a 1000-health LCM ⇒ ~300 heavy-MG holes above the water).</summary>
        public const float AboveWaterlineShare = 0.1f;

        /// <summary>⚠ Design value — the share of a hit on a part INSIDE a watercraft (not its hull) that its health takes; the part's own level takes it whole.</summary>
        public const float InnerPartShare = 0.1f;

        /// <summary>The multiplier on a hit's damage: <see cref="AboveWaterlineShare"/> for a watercraft's HULL (no part, or <see cref="VehiclePart.Hull"/>) hit above its waterline, else 1.</summary>
        /// <param name="plan">The target's body plan.</param>
        /// <param name="hasPart">Did the hit land on a part?</param>
        /// <param name="part">That part.</param>
        /// <param name="hitZ">The hit's height.</param>
        /// <param name="waterlineZ">The craft's origin height (its waterline).</param>
        public static float Share(BodyPlan plan, bool hasPart, byte part, float hitZ, float waterlineZ)
        {
            if (plan != BodyPlan.Watercraft) return 1f;
            if (hasPart && part != VehiclePart.Hull) return 1f;
            return hitZ > waterlineZ ? AboveWaterlineShare : 1f;
        }
    }
}
