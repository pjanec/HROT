using System.Text.Json.Nodes;
using Fdp.Core;
using Fdp.Toolkit.ScenarioRules;

namespace Hrot.Editor.Director
{
    /// <summary>
    /// ⭐ CE-4796 (docs/DESIGN_Scenario_Rules.md §11a) — the READ of a <c>rule(&lt;title&gt;)</c> cue path (<see cref="TrainingPath"/> parses it): the <see cref="ObjectiveStatus"/> of the first rule whose title is
    /// <c>&lt;title&gt;</c>, read from the world (a rule is made at run time — a <c>field</c> cue's static "who" cannot name it). <c>need</c> = ProgressNeed, <c>cur</c> = ProgressCur, <c>state</c> = the state name.
    /// Null until the rule has REPORTED (an empty Reason), so a row judges a rule only once it has said something.
    /// </summary>
    public static class RuleCue
    {
        public static JsonNode? Read(EntityRepository world, string title, string kind)
        {
            if (!world.IsComponentTypeRegistered<ObjectiveStatus>()) return null;
            foreach (var e in world.Query().With<ObjectiveStatus>().Build())
            {
                ref readonly var st = ref world.GetComponentRO<ObjectiveStatus>(e);
                if (st.Title.ToString() != title) continue;
                if (st.Reason.ToString().Length == 0) return null;
                return kind switch { "ruleNeed" => JsonValue.Create(st.ProgressNeed), "ruleCur" => JsonValue.Create(st.ProgressCur), _ => JsonValue.Create(st.State.ToString()) };
            }
            return null;
        }
    }
}
