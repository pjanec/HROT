using System;
using System.Text.Json.Nodes;
using Fdp.Core;
using Fdp.Toolkit.Scenario;
using Fdp.Toolkit.ScenarioRules;
using Hrot.CGF.Orchestration.Handlers;

namespace Hrot.Editor.Director
{
    /// <summary>
    /// ⭐ CE-4767 (docs/DESIGN_Scenario_Regression.md §18 ED-3) — the READ of an <c>episode(&lt;name&gt;)</c> cue path (<see cref="TrainingPath"/> parses it): what a running episode looks like in the
    /// world, by the §42 rule (EP-20 — no result component: the result is the course instance's <c>EvaluationClose</c> + its root's <c>ObjectiveStatus</c>). The course instance is found by
    /// <see cref="CgfEpisodeLoadHandler.FindCourseInstance"/> — the ONE finder the stop uses. Values are the enum names (<c>Running</c> · <c>Closing</c> · <c>Ended</c>, <c>Achieved</c> …).
    /// </summary>
    public static class EpisodeCue
    {
        public static JsonNode? Read(EntityRepository world, Guid episode, string kind)
        {
            if (kind == "episodeEntities") return JsonValue.Create(CgfEpisodeLoadHandler.CollectEpisodeNetworkIds(world, episode).Count);
            var instance = CgfEpisodeLoadHandler.FindCourseInstance(world, episode);
            if (instance.IsNull) return null;   // not started yet (or a scenario episode: no course instance), or already removed
            if (kind == "episodePhase")
                return JsonValue.Create((world.IsComponentTypeRegistered<EvaluationClose>() && world.HasComponent<EvaluationClose>(instance)
                    ? world.GetComponentRO<EvaluationClose>(instance).Phase : ExercisePhase.Running).ToString());
            var root = RootOf(world, instance);
            if (root.IsNull) return null;
            ref readonly var st = ref world.GetComponentRO<ObjectiveStatus>(root);
            return kind == "episodeRootState" ? JsonValue.Create(st.State.ToString()) : JsonValue.Create(Math.Round((double)st.Score, 4));
        }

        /// <summary>The course's ROOT objective: an objective (not a trigger) made by <paramref name="instance"/> whose parent is not another entity of the same instance.</summary>
        public static Entity RootOf(EntityRepository world, Entity instance)
        {
            if (!world.IsComponentTypeRegistered<ObjectiveStatus>() || !world.IsComponentTypeRegistered<MacroOrigin>()) return Entity.Null;
            bool links = world.IsComponentTypeRegistered<ObjectiveLinks>();
            foreach (var e in world.Query().With<ObjectiveStatus>().With<MacroOrigin>().WithLifecycle(EntityLifecycle.All).Build())
            {
                if (world.GetComponentRO<MacroOrigin>(e).Instance.Resolve(world) != instance || world.GetComponentRO<ObjectiveStatus>(e).Role == ObjectiveRole.Trigger) continue;
                if (links && world.HasComponent<ObjectiveLinks>(e))
                {
                    var parent = world.GetComponentRO<ObjectiveLinks>(e).Parent.Resolve(world);
                    if (!parent.IsNull && world.IsAlive(parent) && world.HasComponent<MacroOrigin>(parent) && world.GetComponentRO<MacroOrigin>(parent).Instance.Resolve(world) == instance) continue;
                }
                return e;
            }
            return Entity.Null;
        }
    }
}
