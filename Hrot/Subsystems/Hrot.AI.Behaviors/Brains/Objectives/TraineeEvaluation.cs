using System;
using System.Text.Json;
using Fdp.Core;
using Fdp.Toolkit.Replication;
using Fdp.Toolkit.Scenario;
using Fdp.Toolkit.ScenarioRules;

namespace Hrot.AI.Behaviors.Brains.Objectives
{
    /// <summary>
    /// ⭐ CE-4743 part 1 (📄 docs/designs/training/DESIGN_Training_Data_And_Rules.md §31 MT-4) — the per-trainee evaluation's calls from OUTSIDE the brain phase (backend's station-loss /
    /// <c>NodeDeparted</c> handling). Lives beside <see cref="MemberEvaluationBehavior"/>, whose instances it closes.
    /// </summary>
    public static class TraineeEvaluation
    {
        /// <summary>
        /// Closes the evaluation instance(s) <c>MemberEvaluation</c> inserted for <paramref name="traineeMan"/> — through §28's <see cref="InstanceClose.Close"/> (nested instances close with it).
        /// <b>Serial callers only</b> (it writes another entity): never from inside a per-entity phase. Returns false when he has no instance (or no stable id).
        /// <para>⚠ The instance is found by its ARGS, not by re-deriving its GUID: the derived id includes the tick of the insertion (<see cref="Verbs.MacroInsertion.Request"/>), which this
        /// call cannot know. An instance of this man is a <see cref="MacroInstance"/> whose <c>subject</c> arg is his <see cref="EntityGuid"/> — exactly what MemberEvaluation passes.</para>
        /// </summary>
        public static bool CloseFor(EntityRepository world, Entity traineeMan, string reason)
        {
            if (traineeMan.IsNull || !world.IsAlive(traineeMan) || !world.IsComponentTypeRegistered<EntityGuid>() || !world.HasComponent<EntityGuid>(traineeMan)) return false;
            string subject = world.GetComponentRO<EntityGuid>(traineeMan).Value.ToString("D");
            double now = world.IsComponentTypeRegistered<Fdp.Toolkit.Weather.ScenarioClock>() ? ObjectiveHost.Now(world) : 0;
            bool closed = false;
            var instances = new System.Collections.Generic.List<Entity>();
            foreach (var e in world.Query().With<EntityGuid>().WithLifecycle(EntityLifecycle.All).Build())
                if (world.HasManagedComponent<MacroInstance>(e)) instances.Add(e);
            foreach (var e in instances)
            {
                if (!ArgSubjectIs(((Fdp.ModuleHost.Abstractions.ISimulationView)world).GetManagedComponentRO<MacroInstance>(e).ArgsJson, subject)) continue;
                InstanceClose.Close(world, e, (SimInstant)now, reason);
                closed = true;
            }
            return closed;
        }

        private static bool ArgSubjectIs(string argsJson, string subject)
        {
            if (string.IsNullOrWhiteSpace(argsJson) || argsJson.IndexOf(subject, StringComparison.Ordinal) < 0) return false;
            try
            {
                using var doc = JsonDocument.Parse(argsJson);
                return doc.RootElement.ValueKind == JsonValueKind.Object && doc.RootElement.TryGetProperty("subject", out var s) && s.ValueKind == JsonValueKind.String && s.GetString() == subject;
            }
            catch (JsonException) { return false; }
        }
    }
}
