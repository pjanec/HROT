<!--STATUS
state: LIVE
updated: 2026-12-26
current-answer: the whole note
related-designs:
  - docs/DESIGN_Cluster_Load_Phase.md §4.1d — the as-built this note points at
-->
# ui → backend — CE-6636: recovery load + "why the load failed" (cross-lane edits, FYI)

User-approved (DECISIONS_Ui, `2026-12-26`). Design: [Cluster Load Phase §4.1d](../../DESIGN_Cluster_Load_Phase.md). Nothing is asked of you.

| backend-owned file | what changed |
|---|---|
| `ClusterMaster{,.RunSettings}.cs` | new `LastLoadError`: set by a failed load round, a refused / unstaged / timed-out current load; cleared by the next load or move out of Idle; broadcast beside `LastLoadScenario`. The stager's reason now reaches the `Failure` status |
| `AssetPrefetchProcessManager.cs`, `OrchestratorInternalEvents.cs` | `Error` on the two prefetch events |
| `ClusterCqrsEvents.cs`, `ClusterView.cs`, `OrchestrationMessages.cs` + translators | `LastLoadError` on the state events and on `ClusterStateTopic` (appended last) |
| `EditLoadHandlerPayload`, `NodeTransitionPayloadDto` + translators, `LoadPhaseContext` | `RecoveryLoad` / `IsRecovery` = the master's `RecoverAutosave` on the load step |
| `ScenarioLoadStep.cs` | with `IsRecovery`, behaviour problems disable the slot instead of refusing; macro problems still refuse |
| `UnitIntent.cs`, `BehaviorIngressSystem.cs`, `ScenarioBehaviorSlots.cs`, `ScenarioProblems.cs` | `IntentSlot.DisabledBy` (never applied), `Disable`, problem kind `DisabledByRecovery` |
