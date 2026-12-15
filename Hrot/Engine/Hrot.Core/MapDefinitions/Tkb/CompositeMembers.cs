using System.Numerics;
using Fdp.Core;
using Fdp.Core.CommandHierarchy;

namespace Hrot.Map.Definitions.Tkb
{
    /// <summary>One man of a composite placed WITH ITS MEN: his type, role, fire team, name and place in the unit's own frame.</summary>
    /// <param name="TkbType">The slot's child type.</param>
    /// <param name="Designation">His tactical role in the unit.</param>
    /// <param name="FireTeam">His fire team (<c>None</c> for the leader and for a slot that names none).</param>
    /// <param name="Name">His name, "&lt;unit&gt; [A|B ]&lt;role&gt;" (DESIGN_Add_Entity_Picker §2k K-4).</param>
    /// <param name="Offset">Metres from the unit's place in the unit's BODY frame: +X ahead, +Y to the left, Z 0 (K-3). The creation tail turns it by the unit's rotation.</param>
    /// <param name="Composition">⭐ CE-4980 — when the member is itself a UNIT (a platoon's squad), its own composition: the creation tail places ITS men around it in turn. Null for a man.</param>
    public readonly record struct CompositeMember(TkbTypeId TkbType, TacticalDesignation Designation, FireTeam FireTeam, string Name, Vector3 Offset, TkbCompositionDef? Composition = null);

    /// <summary>
    /// ⭐ <c>CE-4953</c> (DESIGN_Add_Entity_Picker §2k) — the men of a composite placed <i>with its men</i>, from its <see cref="TkbCompositionDef"/>: pure, so the layout and the names
    /// are railed without a world. <c>CreateEntityRequestSystem</c> spawns one entity per returned member (step 5's per-child shape).
    /// <para>K-3 layout: a man with no fire team (the leader) 2 m ahead; fire team A a column 3 m to the left, B 3 m to the right (C / D 6 m out), each column's men 3 m apart,
    /// the team leader level with the unit. K-4 names: "&lt;unit&gt; Leader", "&lt;unit&gt; A Team Leader", "&lt;unit&gt; A Automatic Rifleman", …</para>
    /// </summary>
    public static class CompositeMembers
    {
        /// <summary>Metres ahead of the click the no-team men stand.</summary>
        public const float LeaderAhead = 2f;
        /// <summary>Metres between a fire team's column and the unit's axis (A left, B right; C / D twice as far).</summary>
        public const float TeamLateral = 3f;
        /// <summary>Metres between two men of one column.</summary>
        public const float Spacing = 3f;

        /// <summary>⭐ CE-4980 — metres of open ground between two sub-units standing side by side (a platoon's squads, a company's platoons).</summary>
        public const float UnitGap = 10f;

        /// <summary>⭐ CE-4980 — the deepest nesting walked (company → platoon → squad → man is 3); a composition that names itself stops here instead of looping.</summary>
        public const int MaxDepth = 4;

        /// <summary>The men of <paramref name="comp"/> in slot order, each slot <c>Count</c> times — every member a man (no sub-unit lookup).</summary>
        public static List<CompositeMember> Of(TkbCompositionDef comp, string parentName) => Of(comp, parentName, null);

        /// <summary>
        /// ⭐ CE-4980 — the members of <paramref name="comp"/>, where <paramref name="unitOf"/> says which child types are themselves UNITS (their composition, or null for a man).
        /// A sub-unit is named by its echelon (<i>"Platoon 1 Squad 2"</i>), stands level with the unit, and the sub-units of one slot stand side by side, as far apart as
        /// one is wide plus <see cref="UnitGap"/> — so a platoon's squads, each with its men around it, never overlap. Its <see cref="CompositeMember.Composition"/> is set.
        /// </summary>
        public static List<CompositeMember> Of(TkbCompositionDef comp, string parentName, System.Func<TkbTypeId, TkbCompositionDef?>? unitOf) => Of(comp, parentName, unitOf, 0);

        private static List<CompositeMember> Of(TkbCompositionDef comp, string parentName, System.Func<TkbTypeId, TkbCompositionDef?>? unitOf, int depth)
        {
            var men = new List<CompositeMember>();
            var column = new int[5];   // men placed so far per fire team (index = (int)FireTeam)
            foreach (var slot in comp.Subordinates)
            {
                int count = slot.Count < 1 ? 1 : slot.Count;
                var sub = depth < MaxDepth ? unitOf?.Invoke(slot.TkbType) : null;
                if (sub is { Subordinates.Count: > 0 })
                {
                    float apart = 2f * HalfWidth(sub, unitOf, depth + 1) + UnitGap;
                    for (int i = 0; i < count; i++)
                    {
                        string unitName = $"{parentName} {sub.Echelon}" + (count > 1 ? $" {i + 1}" : "");
                        men.Add(new CompositeMember(slot.TkbType, slot.Designation, slot.FireTeam, unitName, new Vector3(0f, ((count - 1) / 2f - i) * apart, 0f), sub));
                    }
                    continue;
                }
                for (int i = 0; i < count; i++)
                {
                    int team = (int)slot.FireTeam;
                    string teamText = slot.FireTeam == FireTeam.None ? "" : slot.FireTeam + " ";
                    string role = RoleText(slot.Designation, slot.FireTeam);
                    string name = $"{parentName} {teamText}{role}" + (count > 1 ? $" {i + 1}" : "");

                    Vector3 offset;
                    if (team == 0 || team >= column.Length)
                        offset = new Vector3(LeaderAhead, (count > 1 ? ((count - 1) / 2f - i) * Spacing : 0f), 0f);
                    else
                    {
                        float side = (team + 1) / 2 * TeamLateral * (team % 2 == 1 ? 1f : -1f);   // A +3, B -3, C +6, D -6
                        offset = new Vector3(-Spacing * column[team]++, side, 0f);
                    }
                    men.Add(new CompositeMember(slot.TkbType, slot.Designation, slot.FireTeam, name, offset));
                }
            }
            return men;
        }

        /// <summary>
        /// ⭐ CE-4980 — THE rule for "this child type is itself a unit placed with its men": a composition with slots and NO child blueprints (those are the creation
        /// tail's step 5). The ONE resolver the creation tail and the picker's <i>Men</i> fact both pass to <see cref="Of(TkbCompositionDef, string, System.Func{TkbTypeId, TkbCompositionDef?})"/>.
        /// </summary>
        public static System.Func<TkbTypeId, TkbCompositionDef?> UnitsIn(Fdp.Interfaces.ITkbDatabase tkb)
            => type => tkb.TryGetByType((long)type, out var t) && t.ChildBlueprints.Count == 0
                       && t.GetDescriptor<TkbCompositionDef>() is { Subordinates.Count: > 0 } c ? c : null;

        /// <summary>⭐ CE-4980 — the MEN a unit placed with its men brings, down through its sub-units (a platoon: 27; its 3 squads are not men).</summary>
        public static int MenIn(TkbCompositionDef comp, System.Func<TkbTypeId, TkbCompositionDef?>? unitOf) => MenIn(comp, unitOf, 0);

        private static int MenIn(TkbCompositionDef comp, System.Func<TkbTypeId, TkbCompositionDef?>? unitOf, int depth)
        {
            int n = 0;
            foreach (var m in Of(comp, "", unitOf, depth))
                n += m.Composition is { } c ? (depth + 1 < MaxDepth ? MenIn(c, unitOf, depth + 1) : 0) : 1;
            return n;
        }

        /// <summary>⭐ CE-4980 — how far the unit's members reach to either side of its axis (metres), its sub-units' own reach included.</summary>
        private static float HalfWidth(TkbCompositionDef comp, System.Func<TkbTypeId, TkbCompositionDef?>? unitOf, int depth)
        {
            float half = 0f;
            foreach (var m in Of(comp, "", unitOf, depth))
            {
                float reach = System.MathF.Abs(m.Offset.Y) + (m.Composition is { } c && depth < MaxDepth ? HalfWidth(c, unitOf, depth + 1) : 0f);
                if (reach > half) half = reach;
            }
            return half;
        }

        private static string RoleText(TacticalDesignation d, FireTeam team) => d switch
        {
            TacticalDesignation.SquadLeader       => "Leader",
            TacticalDesignation.TeamLeader        => "Team Leader",
            TacticalDesignation.AutomaticRifleman => "Automatic Rifleman",
            TacticalDesignation.MachineGunner     => "Machine Gunner",
            TacticalDesignation.AntiTank          => "Anti-Tank",
            TacticalDesignation.Wingman           => team == FireTeam.None ? "Member" : "Rifleman",
            TacticalDesignation.Undefined         => "Member",
            _                                     => d.ToString(),
        };
    }
}
