using System;
using System.Collections.Generic;
using System.Text.Json;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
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
        /// <summary>⭐ CE-4745 (§45) — the reasons a life's instance closes with besides the caller's own ("left", "station lost"): his man died; his next man took over (<c>onDeath: continue</c>).</summary>
        public const string Died = "died", Respawned = "respawned";

        /// <summary>Every instance of <paramref name="traineeMan"/>, whichever course it belongs to (a check-out "left", a lost station — the deploy server's <c>TrainingGate.CloseEvaluation</c>).</summary>
        public static bool CloseFor(EntityRepository world, Entity traineeMan, string reason) => CloseFor(world, traineeMan, reason, null);

        /// <summary>
        /// Closes the evaluation instance(s) <c>MemberEvaluation</c> inserted for <paramref name="traineeMan"/> — through §28's <see cref="InstanceClose.Close"/> (nested instances close with it).
        /// An instance already closing or ended is left as it is (the first reason stands). <b>Serial callers only</b> (it writes another entity): never from inside a per-entity phase. Returns false when he has no instance (or no stable id).
        /// <para>⚠ The instance is found by its ARGS, not by re-deriving its GUID: the derived id includes the tick of the insertion (<see cref="Verbs.MacroInsertion.Request"/>), which this
        /// call cannot know. An instance of this man is a <see cref="MacroInstance"/> whose <c>subject</c> arg is his <see cref="EntityGuid"/> — exactly what MemberEvaluation passes.</para>
        /// </summary>
        /// <param name="parent">⭐⭐ CE-3898 (fixes CE-3552; TDR-11) — when given, only the instances of THAT course (their <c>parent</c> arg): a course's death close never touches another course's
        /// instance of the same man, which follows its own <c>onDeath</c>. Null (a check-out "left", a lost station) closes every instance of his — he is gone from every course.</param>
        public static bool CloseFor(EntityRepository world, Entity traineeMan, string reason, string? parent)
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
                string args = ((Fdp.ModuleHost.Abstractions.ISimulationView)world).GetManagedComponentRO<MacroInstance>(e).ArgsJson;
                if (!ArgSubjectIs(args, subject)) continue;
                if (parent is not null && ArgOf(args, "parent") != parent) continue;   // ⭐ CE-3898 — another course's instance of him: its own onDeath decides
                if (world.IsComponentTypeRegistered<EvaluationClose>() && world.HasComponent<EvaluationClose>(e) && world.GetComponentRO<EvaluationClose>(e).Phase != ExercisePhase.Running) continue;   // ⭐ CE-4745: already closing / ended — its reason and time stand
                InstanceClose.Close(world, e, (SimInstant)now, reason);
                closed = true;
            }
            return closed;
        }

        private static bool ArgSubjectIs(string argsJson, string subject) => ArgOf(argsJson, "subject") == subject;

        /// <summary>
        /// ⭐ CE-4776 (§43 OS-3) — the string value of <paramref name="key"/> in an instance's args JSON object, or null (absent, not a string, not JSON). The ONE reader of the reserved <c>subject</c> / <c>parent</c>
        /// keys <see cref="MemberEvaluationBehavior"/> writes — the flow finds "his" member instance by it, the episode stop tells a member's instance from the course's.
        /// </summary>
        public static string? ArgOf(string argsJson, string key)
        {
            if (string.IsNullOrWhiteSpace(argsJson) || argsJson.IndexOf(key, StringComparison.Ordinal) < 0) return null;
            try
            {
                using var doc = JsonDocument.Parse(argsJson);
                return doc.RootElement.ValueKind == JsonValueKind.Object && doc.RootElement.TryGetProperty(key, out var s) && s.ValueKind == JsonValueKind.String ? s.GetString() : null;
            }
            catch (JsonException) { return null; }
        }

        /// <summary>⭐ CE-4776 — true for the args of a MEMBER instance (<c>MemberEvaluation</c> writes BOTH reserved keys, <c>subject</c> and <c>parent</c>); a course instance never carries both.</summary>
        public static bool IsMemberArgs(string argsJson) => ArgOf(argsJson, "subject") is not null && ArgOf(argsJson, "parent") is not null;

        /// <summary>⭐ CE-4776 / CH-2 (CE-4803) — <paramref name="e"/> is a per-trainee MEMBER evaluation instance (not a course): the ONE test the course stop, the removal and the close-by-rule share.</summary>
        public static bool IsMemberInstance(EntityRepository world, Entity e) =>
            world.HasManagedComponent<MacroInstance>(e) && IsMemberArgs(((ISimulationView)world).GetManagedComponentRO<MacroInstance>(e).ArgsJson);

        /// <summary>⭐ The episode's per-trainee MEMBER instances — the tagged <c>MacroInstance</c>s whose args are a member's (they are inserted by the course's <c>MemberEvaluation</c> and carry the course's tag, NOT nested in it).
        /// Appended to <paramref name="into"/> (a new list when null) and returned. Not a hot path.</summary>
        public static List<Entity> EpisodeMembers(EntityRepository world, EpisodeId episode, List<Entity>? into = null)
        {
            var list = into ?? new List<Entity>();
            if (!world.IsComponentTypeRegistered<EpisodeTag>()) return list;
            foreach (var e in world.Query().With<EpisodeTag>().WithLifecycle(EntityLifecycle.All).Build())
                if (world.GetComponentRO<EpisodeTag>(e).EpisodeId == episode && IsMemberInstance(world, e)) list.Add(e);
            return list;
        }

        /// <summary>
        /// ⭐ CH-2 (CE-4803 CH2-3; the course stop's step one, CE-4776) — closes every MEMBER instance of <paramref name="episode"/> beside its course, skipping one already Closing or Ended; returns how many it closed.
        /// The ONE implementation: the course STOP (<c>CgfEpisodeLoadHandler.CloseThenRemove</c>) and the course's own close (<c>RuleRequest.Close</c> asked of a COURSE instance, the <c>CloseInstance</c> verb) both call it.
        /// </summary>
        public static int CloseEpisodeMembers(EntityRepository world, EpisodeId episode, SimInstant at, string reason, List<int>? affected = null)
        {
            int closed = 0;
            foreach (var member in EpisodeMembers(world, episode))
            {
                if (world.HasComponent<EvaluationClose>(member) && world.GetComponentRO<EvaluationClose>(member).Phase != ExercisePhase.Running) continue;
                InstanceClose.Close(world, member, at, reason, affected);
                closed++;
            }
            return closed;
        }
    }
}
