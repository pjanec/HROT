using System;
using Fdp.Core;
using Fdp.Toolkit.Aggregate;
using Fdp.Core.CommandHierarchy;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Combat;

namespace Fdp.Toolkit.Squad
{
    /// <summary>
    /// ⭐⭐ <c>CE-2262</c> SL-0 (CB-16, R-2030) — is a member IN THE FIGHT, a UNIT member included? A soldier is when
    /// <see cref="Injury.IsInTheFight"/> says so; a body-less unit (<see cref="UnitEntity"/> — a squad under a platoon) has no
    /// <c>Health</c>, so it is in the fight while at least <see cref="MinEffective"/> of its own members are (recursively: a
    /// platoon counts its squads). ⛔ Before this a unit read as in the fight with every man dead — the runner kept ordering a
    /// wiped-out squad and the platoon's centroid counted it. A unit with no <see cref="UnitRoster"/> at all is taken as in the fight
    /// (nothing to judge by); a roster that EMPTIED (its men destroyed) is out of it.
    /// 📄 <c>docs/designs/group-maneuvers/DESIGN_Building_Clearing.md</c> §7 SL-0, CB-16.
    /// </summary>
    public static class CombatEffective
    {
        /// <summary>The design's default: a unit stays effective while 4 of its members fight — or half its roster when that is
        /// fewer (a 4-man team needs 2).</summary>
        public const int DefaultMinEffective = 4;

        /// <summary>How deep a nested unit is followed (squad → platoon → company …); also ends a mis-authored cycle.</summary>
        public const int MaxDepth = 6;

        /// <summary>How many of <paramref name="rosterCount"/> members must fight for the unit to: <c>min(4, ⌈n/2⌉)</c>, at least 1.</summary>
        public static int MinEffective(int rosterCount)
            => Math.Max(1, Math.Min(DefaultMinEffective, (rosterCount + 1) / 2));

        /// <summary>Is <paramref name="member"/> in the fight — a soldier by his injury state, a unit by its members.</summary>
        public static bool IsInTheFight(ISimulationView view, Entity member) => IsInTheFight(view, member, 0, standing: false);

        /// <summary>How many of <paramref name="unit"/>'s roster members are in the fight (a soldier unit: 0).</summary>
        public static int FightingMembers(ISimulationView view, Entity unit) => Fighting(view, unit, 0, standing: false, out _);

        /// <summary>
        /// ⭐⭐ <c>CE-7015</c> (AQ101 §R E, R-4227 — the rout) — is <paramref name="member"/> STILL STANDING: in the fight (<see cref="IsInTheFight(ISimulationView, Entity)"/>)
        /// AND not broken (<see cref="Behavior.Components.Stresses.IsBroken"/> — fled, surrendered or collapsed); a unit by the same rule over its members. Read ONLY
        /// by the guards that decide a platoon has lost — the defence's fall-back (DA-67 <c>SlotFailing</c>) and the attack's lost assault (AT-9 / AT-10).
        /// ⛔ <see cref="IsInTheFight(ISimulationView, Entity)"/> / <see cref="FightingMembers"/> stay casualties only: the SITREP colour (CB-37), the
        /// centroid, the replay search read them.
        /// </summary>
        public static bool IsStanding(ISimulationView view, Entity member) => IsInTheFight(view, member, 0, standing: true);

        /// <summary>⭐ <c>CE-7015</c> — how many of <paramref name="unit"/>'s roster members are still standing (<see cref="IsStanding"/>).</summary>
        public static int StandingMembers(ISimulationView view, Entity unit) => Fighting(view, unit, 0, standing: true, out _);

        private static bool IsInTheFight(ISimulationView view, Entity member, int depth, bool standing)
        {
            if (member.IsNull || !view.IsAlive(member)) return false;
            // ⭐ agg-behaviors ST-0 ① (RV-5; design §23.7) — a stochastic unit: its live (standing) slots, by the SAME MinEffective rule as a roster
            if (AggregateUnits.IsStochastic(view, member)) return AggregateUnits.InTheFight(view, member, standing);
            if (!IsUnit(view, member))
                return Injury.IsInTheFight(view, member) && !(standing && Behavior.Components.Stresses.IsBroken(view, member));
            if (depth >= MaxDepth) return false;
            if (!view.HasComponent<UnitRoster>(member)) return true;   // composition unknown (no roster yet): as before SL-0
            int fighting = Fighting(view, member, depth, standing, out int count);
            return count > 0 && fighting >= MinEffective(count);       // an EMPTIED roster (its men destroyed) is out of the fight
        }

        private static int Fighting(ISimulationView view, Entity unit, int depth, bool standing, out int count)
        {
            count = 0;
            if (AggregateUnits.IsStochastic(view, unit))   // ⭐ ST-0 ① — its men are its slots
            {
                AggregateUnits.Slots(view, unit, standing, out int live, out int total, out _);
                count = total;
                return live;
            }
            if (!view.HasComponent<UnitRoster>(unit)) return 0;
            ref readonly var roster = ref view.GetComponentRO<UnitRoster>(unit);
            count = roster.Count;
            int fighting = 0;
            for (int i = 0; i < roster.Count; i++)
                if (IsInTheFight(view, roster.SubordinateEntities[i], depth + 1, standing)) fighting++;
            return fighting;
        }

        /// <summary>⭐ <c>CE-13110</c> (naval §10.10) — are <paramref name="unit"/>'s men still aboard a ship (<see cref="Components.StowedAboard"/>)? Not the same as
        /// destroyed: the readers that take "not in the fight" for destroyed ask this first. <see cref="IsInTheFight(ISimulationView, Entity)"/> is unchanged.</summary>
        public static bool IsStowed(ISimulationView view, Entity unit)
        {
            if (unit.IsNull || !view.IsAlive(unit)) return false;
            return view is not EntityRepository repo
                ? view.HasComponent<Components.StowedAboard>(unit)
                : repo.IsComponentTypeRegistered<Components.StowedAboard>() && repo.HasComponent<Components.StowedAboard>(unit);
        }

        /// <summary>A body-less unit commander with a roster.</summary>
        public static bool IsUnit(ISimulationView view, Entity e)
            => view is not EntityRepository repo
                ? view.HasComponent<UnitEntity>(e)
                : repo.IsComponentTypeRegistered<UnitEntity>() && repo.HasComponent<UnitEntity>(e);
    }
}
