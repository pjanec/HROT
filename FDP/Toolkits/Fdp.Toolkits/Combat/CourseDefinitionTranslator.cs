using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Nodes;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Scenario;

namespace Fdp.Toolkit.Combat
{
    /// <summary>
    /// ⭐⭐ CH-2 (CE-4803; marksmanship design section 19 CH2-1) — authors and saves <see cref="CourseDefinition"/> (managed, so the auto-serializer cannot): <c>"CourseDefinition": {"Rows": [{"Target": "&lt;guid&gt; | @Key", "Start": 2, "Up": 8, "FallsWhenHit": true, "Group": 1}], "Shuffle": true, "Seed": 7}</c>.
    /// The row's <c>Target</c> is an <see cref="EntityLink"/> — read and written by its own JSON converter, so a macro's GUID is rebased to ITS instance's silhouette and the spawn's reference remap (<c>EntityRefRemap</c>, which walks the lists of a managed component) fills the live answer.
    /// </summary>
    public sealed class CourseDefinitionTranslator : IEntityScenarioTranslator
    {
        private const string Key = "CourseDefinition";

        public bool IsExtractionSafe => true;   // value data only

        public BitMask512 GetConsumedComponentsMask()
        {
            var mask = new BitMask512();
            int id = ComponentTypeRegistry.GetId(typeof(CourseDefinition));
            mask.SetBit(id >= 0 ? id : GlobalComponentIds.CourseDefinition);
            return mask;
        }

        public bool CanTranslate(EntityRepository repo, Entity entity) => repo.HasManagedComponent<CourseDefinition>(entity);

        public Dictionary<string, object> Extract(EntityRepository repo, Entity entity, IGuidResolver guidResolver)
        {
            var def = ((ISimulationView)repo).GetManagedComponentRO<CourseDefinition>(entity);
            return new Dictionary<string, object> { [Key] = JsonSerializer.SerializeToNode(def ?? new CourseDefinition())! };
        }

        public void Inject(EntityRepository repo, Entity entity, Dictionary<string, object> scenarioData, IGuidResolver guidResolver)
        {
            if (!scenarioData.TryGetValue(Key, out var raw) || raw is not JsonObject obj) return;
            var def = obj.Deserialize<CourseDefinition>() ?? new CourseDefinition();
            repo.RegisterManagedComponent<CourseDefinition>();   // idempotent — a staging repo may not have it yet
            repo.SetManagedComponent(entity, def);
            // ⭐⭐ CE-3895 — the DEFINITION brings its progress: CourseSystem runs every entity holding a CourseProgress, and that is RUNTIME state a scenario does not keep
            //   (CE-168 ignores it on load). ⛔ Before: the course macros authored an empty "CourseProgress": {} as the marker — dropped since CE-168, so no course ran
            //   (mk-qualification / mk-positions never shot). A fresh one, built by CourseSystem on its first step.
            if (repo.IsComponentTypeRegistered<CourseProgress>() && !repo.HasComponent<CourseProgress>(entity)) repo.AddComponent(entity, new CourseProgress());
        }

        public IEnumerable<string> GetOutputDomKeys() => new[] { Key };
    }
}
