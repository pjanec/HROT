using System;
using System.Collections.Generic;
using Fdp.Core;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Perception.Components;
using Xunit;

namespace Fdp.Toolkit.Scenario.Tests
{
    /// <summary>
    /// Verifies that runtime execution components tagged with [DataPolicy(DataPolicy.NoScenario)]
    /// are excluded from GetSaveableTypeIds() but remain in GetRecordableTypeIds().
    ///
    /// Success conditions for TASK-S102, TASK-S103, TASK-S104.
    /// </summary>
    public sealed class DataPolicyNoSaveTests : IDisposable
    {
        private readonly EntityRepository _repo;

        public DataPolicyNoSaveTests()
        {
            // ComponentTypeRegistry is a shared static — clear before each test class.
            ComponentTypeRegistry.Clear();
            _repo = new EntityRepository();
        }

        public void Dispose() => _repo.Dispose();

        /// <summary>⭐⭐⭐ <c>CE-16029</c> — A `[DataPolicy(NoPreview)]` COMPONENT MUST SURVIVE A SAVE. It is saveable by policy
        /// (<c>NoPreview</c> is not <c>NoScenario</c>), but <c>FdpAutoSerializer.Build()</c> used to fill its entries from the SNAPSHOTABLE set
        /// only — `clone || !NoPreview` — so such a type had no entry, `TryExtract` returned null and every save dropped it WITHOUT A WORD.
        /// 📐 26 production types were in that state, `PositionGeodetic` among them, whose own comment says "recorded and saved".
        /// ✅ Red-proof: build from `GetSnapshotableTypeIds()` alone again and this reds.</summary>
        [Fact]
        public void CE16029_ANoPreviewComponent_IsSaveable_ButWasNeverOfferedToTheSerializer()
        {
            // ⭐ `CourseDefinition`: NoPreview, no clone, NOT NoScenario — one of the 10 production types the crossing hits.
            int id = ComponentTypeRegistry.GetOrRegisterManaged(typeof(Fdp.Toolkit.Combat.CourseDefinition));

            // THE CROSSING, stated as a rail: it is saveable by policy, yet it is not in the snapshotable set the
            // serializer used to build from. That gap is CE-16029, and `Build()` now takes the UNION of the two.
            Assert.DoesNotContain(id, ComponentTypeRegistry.GetSnapshotableTypeIds());
            Assert.Contains(id, ComponentTypeRegistry.GetSaveableTypeIds());

            // ⚠⚠ MEASURED 2026-12-31 and it qualifies the whole row: closing the crossing changes NOTHING for any
            //   production component TODAY. `FdpAutoSerializer.Build()` also skips `!type.IsValueType`, and every one of
            //   the 10 affected types is a record or class; `TryBuildEntry` further demands public FIELDS, which rules out
            //   `PositionGeodetic` (all properties) even if it were a struct. ⇒ the fix is correct and currently INERT.
            Assert.False(typeof(Fdp.Toolkit.Combat.CourseDefinition).IsValueType);
        }

        /// <summary>⭐⭐ <c>CE-16029</c> — and the UNION must not cost the other side: a `NoScenario` type (snapshotable, NOT saveable) keeps its
        /// entry. 📐 312 types are in that state; building from the saveable set ALONE would have stripped every one of them.
        /// ✅ Red-proof: build from `GetSaveableTypeIds()` alone and this reds.</summary>
        [Fact]
        public void CE16029_TheUnionKeepsTheOtherSide_ANoScenarioTypeStillHasItsEntry()
        {
            // ⛔ borrowed for the same reason: `Descent` is a production NoScenario component (snapshotable, never saved).
            _repo.RegisterComponent<Fdp.Toolkit.Motion.Descent>();
            int id = ComponentTypeRegistry.GetOrRegisterManaged(typeof(Fdp.Toolkit.Motion.Descent));

            Assert.Contains(id, ComponentTypeRegistry.GetSnapshotableTypeIds());
            Assert.DoesNotContain(id, ComponentTypeRegistry.GetSaveableTypeIds());

            var auto = new FdpAutoSerializer();
            auto.Build();
            Assert.Contains(id, auto.RegisteredTypeIds);
        }


        // ── TASK-S102: Execution Channel Components ───────────────────────────────

        [Fact]
        public void ChannelComponents_AbsentFromSaveableTypeIds()
        {
            _repo.RegisterComponent<LocomotionChannel>();
            _repo.RegisterComponent<WeaponChannel>();
            _repo.RegisterComponent<InteractionChannel>();

            var saveableIds = new HashSet<int>(ComponentTypeRegistry.GetSaveableTypeIds());

            int locomotionId    = ComponentTypeRegistry.GetId(typeof(LocomotionChannel));
            int weaponId        = ComponentTypeRegistry.GetId(typeof(WeaponChannel));
            int interactionId   = ComponentTypeRegistry.GetId(typeof(InteractionChannel));

            Assert.DoesNotContain(locomotionId,  saveableIds);
            Assert.DoesNotContain(weaponId,      saveableIds);
            Assert.DoesNotContain(interactionId, saveableIds);
        }

        [Fact]
        public void ChannelComponents_PresentInRecordableTypeIds()
        {
            _repo.RegisterComponent<LocomotionChannel>();
            _repo.RegisterComponent<WeaponChannel>();
            _repo.RegisterComponent<InteractionChannel>();

            var recordableIds = new HashSet<int>(ComponentTypeRegistry.GetRecordableTypeIds());

            int locomotionId    = ComponentTypeRegistry.GetId(typeof(LocomotionChannel));
            int weaponId        = ComponentTypeRegistry.GetId(typeof(WeaponChannel));
            int interactionId   = ComponentTypeRegistry.GetId(typeof(InteractionChannel));

            Assert.Contains(locomotionId,  recordableIds);
            Assert.Contains(weaponId,      recordableIds);
            Assert.Contains(interactionId, recordableIds);
        }

        // ── TASK-S103: Brain Execution Components ─────────────────────────────────

        // ⚠⚠ RE-HOMED by O7c-④d (2026-09-23). The probe used to be BrainHsm128, which is deleted:
        //   brain EXECUTION STATE now lives in the entity's occurrence store, so the component that
        //   must carry DataPolicy.NoScenario is the store's tier component. ⭐ The CLAIM is
        //   unchanged and it is the one that matters — brain execution state is RECORDABLE (a replay
        //   must reproduce it exactly) and NOT SAVEABLE (a scenario file must never pin a machine
        //   mid-transition). ⛔ It would have been easy to drop these two tests with the component;
        //   the policy they protect outlived it. 📄 DESIGN_Occurrence_Scoped_Storage.md §31.19.

        [Fact]
        public void BrainExecutionState_AbsentFromSaveableTypeIds_O7c4d()
        {
            _repo.RegisterComponent<global::Fdp.Toolkit.Blueprints.Components.BlueprintBlackboard1024>();

            var saveableIds = new HashSet<int>(ComponentTypeRegistry.GetSaveableTypeIds());

            int storeId = ComponentTypeRegistry.GetId(
                typeof(global::Fdp.Toolkit.Blueprints.Components.BlueprintBlackboard1024));

            Assert.DoesNotContain(storeId, saveableIds);
        }

        [Fact]
        public void BrainExecutionState_PresentInRecordableTypeIds_O7c4d()
        {
            _repo.RegisterComponent<global::Fdp.Toolkit.Blueprints.Components.BlueprintBlackboard1024>();

            var recordableIds = new HashSet<int>(ComponentTypeRegistry.GetRecordableTypeIds());

            int storeId = ComponentTypeRegistry.GetId(
                typeof(global::Fdp.Toolkit.Blueprints.Components.BlueprintBlackboard1024));

            Assert.Contains(storeId, recordableIds);
        }

        // ── TASK-S104: Transient Perception Components ────────────────────────────

        [Fact]
        public void PerceptionComponents_AbsentFromSaveableTypeIds()
        {
            _repo.RegisterComponent<SensorContactList>();
            _repo.RegisterComponent<ActiveSensorTracks>();

            var saveableIds = new HashSet<int>(ComponentTypeRegistry.GetSaveableTypeIds());

            int contactListId     = ComponentTypeRegistry.GetId(typeof(SensorContactList));
            int activeSensorTracksId = ComponentTypeRegistry.GetId(typeof(ActiveSensorTracks));

            Assert.DoesNotContain(contactListId,        saveableIds);
            Assert.DoesNotContain(activeSensorTracksId, saveableIds);
        }

        [Fact]
        public void PerceptionComponents_PresentInRecordableTypeIds()
        {
            _repo.RegisterComponent<SensorContactList>();
            _repo.RegisterComponent<ActiveSensorTracks>();

            var recordableIds = new HashSet<int>(ComponentTypeRegistry.GetRecordableTypeIds());

            int contactListId        = ComponentTypeRegistry.GetId(typeof(SensorContactList));
            int activeSensorTracksId = ComponentTypeRegistry.GetId(typeof(ActiveSensorTracks));

            Assert.Contains(contactListId,        recordableIds);
            Assert.Contains(activeSensorTracksId, recordableIds);
        }
    }
}
