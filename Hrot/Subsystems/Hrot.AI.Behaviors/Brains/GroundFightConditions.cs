using Fdp.Core;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Perception.Events;

namespace Hrot.AI.Behaviors.Brains
{
    /// <summary>
    /// ⭐⭐ <c>CE-13057</c> ① (R-4416, 📄 docs/designs/modern-front/DESIGN_Trench_Fighting.md §13.2 TD-2 / §13.3 TD-3) — "A GROUND FIGHT IS ON":
    /// the unit has been fired on, or met the enemy, within <see cref="Seconds"/>. The guard of the SOPs' drone rows: in a ground fight the
    /// fight stays the reaction, and a drone heard overhead no longer sends every man to shelter. 📐 Measured (coordinator, CE-13057): the squad's
    /// drone row sat above "squad under fire" with no guard, the lone man's above hit / near miss / contact ⇒ a drone sensed in the last 3 s won
    /// over the fight, even mid-assault. Reads only the unit's own <see cref="RecentSenses"/> (per-entity rule). ⭐ The fire senses are published
    /// per round (<c>SquadSensing</c>: every member's Hit / NearMiss edge), so the window stays open for as long as the shooting goes on.
    /// </summary>
    public static class GroundFightConditions
    {
        /// <summary>How long (sim s) after the last round at the unit, or its first contact, the ground fight counts as on.</summary>
        public const double Seconds = 10.0;

        /// <summary>The SQUAD (its commander's senses): no member fired on (<c>SquadUnderFire</c>) and no new contact (<c>SquadContact</c>)
        /// within <see cref="Seconds"/>.</summary>
        [Fbt.Kernel.SharedAiCondition]
        public static bool SquadNotInAGroundFight(Entity self, EntityRepository world)
            => !RecentSensesOf.Within(world, self, SensorChange.SquadUnderFire, Seconds)
               && !RecentSensesOf.Within(world, self, SensorChange.SquadContact, Seconds);

        /// <summary>The MAN: not hit, no near miss and no first contact within <see cref="Seconds"/>.</summary>
        [Fbt.Kernel.SharedAiCondition]
        public static bool NotInAGroundFight(Entity self, EntityRepository world)
            => !RecentSensesOf.Within(world, self, SensorChange.Hit, Seconds)
               && !RecentSensesOf.Within(world, self, SensorChange.NearMiss, Seconds)
               && !RecentSensesOf.Within(world, self, SensorChange.FirstThreat, Seconds);
    }
}
