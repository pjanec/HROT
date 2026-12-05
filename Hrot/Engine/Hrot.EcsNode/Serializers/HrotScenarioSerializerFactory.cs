using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Blueprints;
using Fdp.Toolkit.Scenario;
using Hrot.Common.Scenario;

namespace Hrot.SimHost.Serializers
{
    public static class HrotScenarioSerializerFactory
    {
        /// <param name="unknownComponentPolicy">
        /// What to do with a component the registry cannot resolve. Defaults to
        /// <see cref="UnknownComponentPolicy.Throw"/>, which is what the editor, CLI tooling and
        /// CI want. ⭐ A live-cluster node passes <see cref="UnknownComponentPolicy.WarnAndSkip"/>
        /// so one retired component cannot make a whole scenario unloadable — measured 2026-09-28,
        /// when P4's unmigrated BrainBlackboard did exactly that to every shipped scenario.
        /// </param>
        public static ScenarioSerializer Build(
            BehaviorRegistry behaviorRegistry,
            BlueprintRegistry? blueprintRegistry = null,
            UnknownComponentPolicy unknownComponentPolicy = UnknownComponentPolicy.Throw)
        {
            var builder = new ScenarioSerializerBuilder(HrotSubsystemTypes.Scenario)
                .WithUnknownComponentPolicy(unknownComponentPolicy)
                .RegisterTranslator(new MissionPlanTranslator(behaviorRegistry))
                .RegisterTranslator(new TargetMemoryTranslator())
                .RegisterTranslator(new CombatTemperamentTranslator())   // ⭐ AQ89 B (R-269)
                .RegisterTranslator(new CombatProficiencyTranslator())   // ⭐ CE-2273 DA-A — a man's or a unit's authored proficiency
                .RegisterTranslator(new PassengerBufferTranslator())
                .RegisterTranslator(new VisHierarchyNodeTranslator())
                .RegisterTranslator(new IsEmbarkedTagTranslator())
                .RegisterTranslator(new PersonalRouteRefTranslator())
                .RegisterTranslator(new UnitSubordinateTranslator())
                .RegisterTranslator(new EditablePolylineTranslator())
                .RegisterTranslator(new Fdp.Toolkit.Combat.CourseDefinitionTranslator())   // ⭐ CH-2 (CE-4803) — a course's schedule, authored in a course macro
                .RegisterTranslator(new ParamBindingsTranslator())   // ⭐ macros S3a ① (SR-163) — a binding survives a save
                .RegisterTranslator(new Fdp.Toolkit.Behavior.Devices.DeviceParamsTranslator())   // ⭐ CE-4735 — a placed device's own params (its device parameter intent)
                .RegisterTranslator(new MacroInstanceTranslator())   // ⭐ macros S3a ③ (SR-170) — a macro instance survives a save
                .RegisterTranslator(new VariantFormsTranslator())   // ⭐ CE-3374 (§17.1) — Presence / Positions / a one-of-N macro survive an edit load + save
                .RegisterTranslator(new RoutePlanTranslator())
                .RegisterTranslator(new BrainDiagnosticsTranslator(behaviorRegistry))
                // ⛔ P4-① (2026-09-22): Blackboard1024Translator is GONE with its component. It was an
                //    extract-only clipboard dump gated on HeavyDtoType, which is null everywhere ⇒ it
                //    could only ever emit an empty object. 📄 §30.13.
                .RegisterTranslator(new BTreeTraceWorkingMemoryTranslator(behaviorRegistry))
                .RegisterTranslator(new HsmTraceWorkingMemoryTranslator(behaviorRegistry))
                .RegisterTranslator(new BlueprintStateTranslator(blueprintRegistry))
                .RegisterTranslator(new BrainSnapshotTranslator(behaviorRegistry))   // ⭐ CE-3042 — the unit's AI as a snapshot (R-192)
                .RegisterTranslator(new DisEntityTypeTranslator());

            return builder.Build();
        }
    }
}
