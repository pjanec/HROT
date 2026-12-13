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
    public readonly record struct CompositeMember(TkbTypeId TkbType, TacticalDesignation Designation, FireTeam FireTeam, string Name, Vector3 Offset);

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

        /// <summary>The men of <paramref name="comp"/> in slot order, each slot <c>Count</c> times.</summary>
        public static List<CompositeMember> Of(TkbCompositionDef comp, string parentName)
        {
            var men = new List<CompositeMember>();
            var column = new int[5];   // men placed so far per fire team (index = (int)FireTeam)
            foreach (var slot in comp.Subordinates)
            {
                int count = slot.Count < 1 ? 1 : slot.Count;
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
