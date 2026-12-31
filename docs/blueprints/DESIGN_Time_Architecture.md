<!--STATUS
state: LIVE
build-state: BUILT
updated: 2026-12-26 (§20.1: CE-6644 a frame between steps is not a pause — the obstacle bake's debounce, ui) · 2026-12-03 (§17.y.1: CE-4794 BUILT and proven — StepLanding, STATE EQUAL at 1,1 and 1,4,8 on three scenarios, coordinator) · 2026-12-01 (§17.y: CE-4794 measured, why a verify run is not bit-repeatable: the obstacle bake, the training check-in poll and frame-keyed GUIDs land at a wall-chosen step; lean = CE-3292's step-pinned landing for every frame-polled result, coordinator) · 2026-11-25 (§22: CE-11057 the resume frame is ~3 µs — clock UNCHANGED (change reverted, CE-4689 / CE-4690); motion survives a too-short frame, backend) · 2026-11-21 (§21: CE-11019 a rate change while running re-anchors every slave; CE-11022 the docs describe the anchor model, backend) · 2026-11-10 (§17: CE-3427 C-1 — live play paces slow modules by wall clock from dispatch, backend) · 2026-11-07 (§20: CE-4316 Run to …'s TURBO, the one documented exception, the networkless editor node only; the step a per-run setting, backend) · 2026-10-28 (§18: CE-4087 — a resume to a running master is re-announced and logged, never swallowed; the step set admits a node when it is IN SYNC; the reported stuck clock was NOT reproduced, root cause unproven, backend) · 2026-10-21 (§17: stepped mode is deterministic — sim-time cadence and the step wait for background modules, CE-3292, R-3035, backend) · 2026-10-19 (P8 ① superseded: a module's snapshot carries the frame's clock, CE-3267, backend) · 2026-10-07 (§12a: SnapAndPause is the ONE time discontinuity, takes the whole GlobalTime, keeps the slave roster; ResetForLoadedScenario deleted) · 2026-08-22
merged: T1-T7 + W1/W2 (the drain) are BUILT and MERGED into the coordinator branch. Open per PLAN:
  T4 path-C (debugger->intents) and T5's remaining pause-notion sites. X1/X2 deferred.
verified: coordinator post-merge run 2026-08-22 (HEAD c7fb299d vs 34deca154^) - TimeControlIntegrationTests
  9/0 and SimTimeSyncIntegrationTests 6/0 in ISOLATION, zero NEW failures across the 4 cluster/time
  suites. §13's COORDINATOR POST-MERGE VERIFICATION block has the detail. DEBT-TIME-001 (§14): the FULL
  ClusterRunner.Integration suite is un-gateable (pre-existing DDS crash) - gate via the filtered runs.
current-answer: the whole file. §2-§6 AS-IS (measured) - §7 findings - §8 probes - §9 root cause
  - §10 target/AS-BUILT - §11 replay - §12 the regression net - §13 verification - §15 the two remote
  caches (T7) - §16 the pause-notion roll, site by site (T5) - §17 stepped mode is deterministic (CE-3292) - §20 Run to …'s turbo, the one documented exception (CE-4316).
  The ORDER lives in PLAN_Time_System_Refactor.md.
stale-below: nothing above HISTORY.
known-rot: none. Claims corrected by later measurement are marked CORRECTED inline and keep the
  correction, not the original: AS-1b (the "two roles" claim, withdrawn), AS-2 (the pause barrier),
  P4 (the threading premise), P6' (measured the wrong layer), P3 (the direction of AS-2's
  lateness -- CORRECTED by T7 §15.2, which reversed the change P3 implied).
known-conflict: none.
supersedes: DESIGN_Time_Control_And_Reporting.md and DESIGN_Time_And_Write_Architecture.md, merged
  into this file on 2026-08-21 at the user's request -- they were two halves of one architecture and
  cost two edits per change.
roadmap: PLAN_Time_System_Refactor.md -- the ORDER. T0 (make the integration net work) blocks
  every task derived from this document.
related-designs:
  - ../designs/IG/DESIGN_Linked_Client_Director.md — OWNS the director's LINKED CLIENT (a node extension as the frame sink and sound source, DD-022's HROT half; CE-11017, Q113)
  - docs/DESIGN_Cluster_Load_Phase.md — §9.2 (CE-4087) OWNS the bootstrap latch's roles half: a scenario load waits for a Brain and a MuscleGround node and is refused otherwise; §18 here owns the clock half of the same item
  - ../DESIGN_Replay_Time_Axis_And_Review.md — the replay clock's SIM view (rate per segment, SnapTo over paused stretches) and the review's SnapTo back to the live clock
  - docs/DESIGN_Director_Timeline_Editor.md — TE-19: the shared Timeline panel seeks through ITimeTransportFacade (grown: CanSeek / Seek); in a cluster replay that is this design's ReplaySeek round
  - docs/DESIGN_Checkpoint_And_Dry_Run_Restore.md — D5: a dry-run Stop never restores the clock (§12a), a checkpoint restore does (CE-3299).
  - docs/blueprints/DESIGN_Paused_And_Stepped_Execution.md — OWNS which systems run on a paused frame (an explicit TickMode on every
    system and module, no default) and the step event window that settles §17's OPEN event-visibility item (CE-3293, R-3036)
  - docs/UX/DESIGN_Scenario_Lifecycle_Review.md — §2.8 (LC-10, CE-4316) OWNS Run to …; §20 here owns its turbo exception and the per-run step
  - docs/DESIGN_Film_Director.md — a CONSUMER: paces fixed steps (StepOneTick) against the wall clock for deterministic real-time playback (D-1)
  - docs/blueprints/Architect_Question_91_Player_Nodes.md — §4-D: the step-barrier slave roster becomes the AUTHORITATIVE
    (simulation-role) nodes instead of a name match, and a departed node leaves the pending-ACK set.
-->
# ⭐⭐⭐ TIME — **the whole architecture: who owns it, who changes it, who reads it, and when a write may land**

> ⛔⛔⛔ **NOTHING DERIVED FROM THIS DOCUMENT STARTS UNTIL `T0` IS GREEN** —
> 📄 **[`PLAN_Time_System_Refactor.md`](PLAN_Time_System_Refactor.md)**.
> 🔒 **User, `2026-08-21`:** *"the integration tests are the most important thing we need to make working
> before we touch any time monitoring/control related code."*

> ## ⭐⭐ ONE DOCUMENT, BECAUSE IT IS ONE ARCHITECTURE
> 🔒 **User, `2026-08-21`:** *"can the two time docs be merged into one? they are two parts of the same
> architecture. easy to update as a whole whenever something changes."*
> ⭐ **Merged.** ⛔ The split *(a "time" doc and a "write path" doc)* meant **two edits per change** and a
> cross-citation table that was pure bookkeeping — 📌 and the seam kept leaking: time-only findings lived
> in the write document because it was written first.
>
> | ⭐ how to read it | |
> |---|---|
> | **§2–§5** | ⭐⭐ **AS-IS**, measured — topology · APIs · the 4 control paths · the write path |
> | **§6–§7** | ⭐⭐⭐ **FINDINGS `AS-1`…`AS-14` and PROBES `P1`…`P8`** — **the evidence base** |
> | **§8** | ⭐ **the root cause**, stated once |
> | **§9–§10** | ⭐⭐ **the TARGET** — the read/control APIs, then the drain and the tick |
> | **§11–§13** | the bus pattern · replay · ⭐⭐⭐ **the regression net** |
> | **§14** | ⛔ what is still **not** measured |
> | 📄 **the TASKS and the ORDER** | ⛔⛔ **NOT here** — 📄 `PLAN_Time_System_Refactor.md`. ⭐ The old `TC-1`…`TC-8` and `RF-0`…`RF-11` ids live there as **`T1`…`T7`** and **`W0`…`W5`**, each with its feasibility grade |

---

## 1. ⭐⭐ INVENTORY — **every claim below comes from a query named here** *(`R-74`)*

Graph `home-user-HROT` @ `ac7860dd8`. ⭐ **Every claim below is from a read or a grep named here.**

| # | what | result |
|---|---|---|
| I1 | `search_graph(".*(IsPaused\|IsFrozen\|IsStopped\|PausedBy).*")` | **91** declarations → **12** production notions |
| I2 | `grep "TimeControllerFactory.Create\|new MasterSyncController\|new SlaveSyncController\|new SteppingTimeController\|SetTimeController"` | **the process topology — §2** |
| I3 | reads: `ITimeController` · `ISteppableTimeController` · `IEngineDebugTimeController` · `ITimeTransportFacade` · `ITimeControlGateway` · `MasterSyncController` · `SlaveSyncController` · `TimeControllerFactory` · `GlobalTime` · `ModuleHostKernel.UpdateInternal` · `ClusterMaster` · `ClusterUiCache` · the 3 transport implementations | **the API surface — §3** |
| I4 | `grep "SuspendGlobalTimePush\|SetSingletonUnmanaged(new GlobalTime"` | **4 suspend sites · 3+ singleton writers** |
| I5 | ⭐ **executable** — `ThePauseFlagOnTheClockIsFalseWhilePausedTests` *(4 tests)* | ⭐ the mode/delta claims are **measured**, not read |

---

| # | query | total |
|---|---|---|
| Q1 | `search_graph(name_pattern=".*(IsPaused\|IsFrozen\|IsStopped\|PausedBy).*")` | **91** → 12 production notions *(`Q48` §0)* |
| Q2 | `search_graph(name_pattern=".*(StageFieldMutation\|StageMutation\|DrainStaged\|PendingMutations\|ApplyStaged\|FlushStaged).*")` | **50** |
| Q3 | `trace_path("DataBreakpointManager.DrainPendingMutations", inbound, 3)` | **3** production callers |
| Q4 | `search_graph(name_pattern=".*(SetComponentFieldRaw\|SetComponentRaw\|SetManagedComponentRaw\|WriteLive\|TryWriteWorkingState\|ApplyEdit\|CommitEdit).*", label="Method")` | **37** |
| Q5 | reads in full or in the relevant part: `GlobalTime` · `MasterSyncController` · `MasterSyncTimeControllerAdapter` · `DataBreakpointManager` · `DebugSnapshotProvider` · `SystemScheduler` · `ModuleHostKernel` · `ExecutionPolicy` · `SubsystemOrchestrator` · `ClusterUiCache` · `AiTracerCoordinator` · `AiDebugSessionBase` | — |
| Q8 | `EntityRepository.Sync.cs` `SyncFrom` + `SetSingletonUnmanaged` · `ReferenceReplayLoadHandler.SetSystemsEnabled` | **5 singletons travel, `GlobalTime` NOT among them · 4 groups disabled** |
| Q7 | `grep` for `SuspendGlobalTimePush` · `SetSingletonUnmanaged(new GlobalTime` · the controllers' private fields | **4 suspend sites · 3+ singleton writers · NO retained delta** |
| Q6 | ⭐⭐ **an executable rail** — `ThePauseFlagOnTheClockIsFalseWhilePausedTests`, 4 tests | ⭐ **the only claims here that are MEASURED rather than READ** |

---

## 2. ⭐⭐⭐ AS-IS — **who owns a clock**

```mermaid
graph TD
    subgraph Cluster["THE CLUSTER"]
        ORCH["Orchestrator<br/>MasterSyncController<br/>OrchestratorSubsystem:146"]
        SH["SimHost<br/>SlaveSyncController"]
        IG["IG<br/>SlaveSyncController<br/>IgApplication:726"]
        CGF["CGF<br/>SlaveSyncController<br/>CgfApplication:127"]
        EX["ExCon<br/>SlaveSyncController<br/>ExConSubsystem:192"]
        ORCH -->|"SwitchTimeModeEvent<br/>FrameOrderDescriptor (DDS)"| SH
        ORCH --> IG
        ORCH --> CGF
        ORCH --> EX
    end

    subgraph Ed["THE EDITOR - the SAME cluster, composed all-in-one"]
        EDT["EditorSubsystem:715<br/>TimeRole.Standalone<br/>= MasterSyncController, hosted locally"]
    end

    EDT -.->|"no wire: there is nobody to talk to"| EDT
```

> ## ⭐⭐⭐ THE EDITOR IS NOT A SECOND MASTER — **corrected `2026-08-21` by the user**
> ⛔⛔ **My first edition called it *"a SECOND master"*. That was wrong**, and it is the same failure mode
> as *"two roles"*: a composition fact inflated into an architectural anomaly.
>
> 🔒 **User, verbatim:** *"editor IS the cluster, there is no second parallel master, it is just a
> different composition of the building blocks into an all-in-one editor system, but not changing or
> weakening any distributability rules… it is still the single concept that should exist with no
> exceptions."*
>
> | ⭐ so the rule is ONE, and it holds everywhere | |
> |---|---|
> | ⭐⭐ **exactly one time master per cluster** | ⭐ the editor **hosts that role itself** because it *is* the whole cluster, in one process |
> | ⭐⭐ **the wire is absent, not bypassed** | ⛔ **no distributability rule is weakened** — there are simply no other nodes to serve. 🔒 *"network is reserved for the cgf node if running network-distributed together with other nodes"* |
> | ⛔ **so `AS-12` is a WIRING GAP in one composition** | ⚠ **not evidence of a second concept.** ⭐ It still blocks `TC-3`, and it is still real |

> ### ⭐⭐ AND THE DESIGN PRINCIPLE THAT FOLLOWS — **build the BLOCKS, not "the editor case"**
> 🔒 **User:** *"as the cgf-editor unifications are planned for future (UX session docs), we could try to
> focus on the editor where isolated from the rest - but it might not be feasible as many parts are
> shared and they will need to be shared much more in order to be able to run the debugging on the cgf
> node (non-editor)."*
>
> ⇒ ⭐⭐⭐ **Every target API in §6 must be usable by the CGF node unchanged.** ⛔ An "editor-only" time
> read or an "editor-only" command surface would have to be built twice — 📌 and *"we need a shared X"*
> in this codebase almost always means **X exists and is under-adopted**, which is exactly what §5 found.

### ⭐ The master's own states — **and a pause is TWO-PHASE**

```mermaid
stateDiagram-v2
    [*] --> Continuous
    Continuous --> BarrierPending : SwitchToDeterministic()<br/>barrier = now + Lookahead
    BarrierPending --> Stepping : wall clock crosses the barrier
    Stepping --> Continuous : SwitchToContinuous()
    BarrierPending --> Continuous : SwitchToContinuous()
    Stepping --> Stepping : Step(dt) then one advancing frame

    note right of BarrierPending
        GetMode() still answers Continuous
        DeltaTime is ALREADY zero
    end note
    note right of Stepping
        DeltaTime is zero between steps
        TimeScale is UNCHANGED throughout
    end note
```

⭐⭐ **Measured by rail.** ⇒ ⛔ **`GetMode()` is late; `DeltaTime` is prompt.** 📌 `M-42`.

---

---

## 3. ⭐⭐⭐ AS-IS — **the API surfaces**

```mermaid
classDiagram
    class ITimeController {
        <<interface>>
        +Update() GlobalTime
        +SetTimeScale(float)
        +GetTimeScale() float
        +GetMode() TimeMode
        +GetCurrentState() GlobalTime
        +SeedState(GlobalTime)
    }
    class ISteppableTimeController {
        <<interface>>
        +Step(float) GlobalTime
    }
    class IEngineDebugTimeController {
        <<interface>>
        +bool IsPausedByDebugger
        +RequestPause()
        +RequestResume()
        +RequestStepOneTick()
    }
    class ITimeTransportFacade {
        <<interface>>
        +bool IsPaused
        +double TotalTime
        +float TimeScale
        +TogglePlayPause()
        +Step()
        +Stop()
        +SetTimeScale(float)
    }
    class ITimeControlGateway {
        <<interface>>
        +RequestPause()
        +RequestResume()
        +RequestStep()
        +SetTimeScale(float)
    }
    class GlobalTime {
        <<ECS singleton>>
        +float DeltaTime
        +float TimeScale
        +double TotalTime
        +long FrameNumber
        +bool IsPaused
    }

    ITimeController <|-- ISteppableTimeController
    ISteppableTimeController <|.. MasterSyncController
    ITimeController <|.. SlaveSyncController
    ISteppableTimeController <|.. SteppingTimeController
    IEngineDebugTimeController <|.. MasterSyncTimeControllerAdapter
    MasterSyncTimeControllerAdapter --> MasterSyncController : wraps
    ITimeTransportFacade <|.. EditorTimeTransportAdapter
    ITimeTransportFacade <|.. EditorTimeTransportFacade
    ITimeTransportFacade <|.. ClusterTimeTransportAdapter
    ModuleHostKernel --> ITimeController : Update() each frame
    ModuleHostKernel --> GlobalTime : publishes (suspendable)
```

### ⛔ Five separate reporting surfaces, and they disagree

| # | surface | what it really answers | ⚠ |
|---|---|---|---|
| **①** | ⭐⭐ **`GlobalTime` on the live world** | **what the frame the simulation just ran did** | ⭐ **the only per-frame truth** — ⛔ and it had **zero production readers** until `2026-08-21` |
| **②** | `ITimeController.GetCurrentState()` | **cumulative position + settings** | ⛔ delta is **always 0** — it is a snapshot, not a reading |
| **③** | `ITimeTransportFacade.IsPaused` | **3 implementations, 2 of them byte-identical** — §4 | ⚠ editor arm reads `GetMode()` ⇒ **late by the barrier window** |
| **④** | `IEngineDebugTimeController.IsPausedByDebugger` | `GetMode() == Deterministic` | ⛔ a **MODE**, not a pause; true while merely planning |
| **⑤** | `ClusterUiCache.IsPaused` · `ClusterTimeTransportAdapter._isPaused` | **a REMOTE observation** off `SwitchTimeModeEvent` | ⭐ legitimately cached — ⚠ but **two independent caches of the same event** |

---

---

## 4. ⭐⭐⭐ AS-IS — **the control paths, and there are FOUR**

```mermaid
sequenceDiagram
    autonumber
    actor U as Operator
    participant CM as ClusterMaster
    participant BUS as FdpEventBus
    participant MSC as MasterSyncController
    participant DDS as DDS
    participant SL as Slave nodes

    rect rgb(238,246,255)
    Note over U,SL: PATH A - the CLUSTER path (correct shape)
    U->>CM: ClusterOpRequest PauseTime
    CM->>BUS: SlaveNodeSetUpdatedEvent + PauseTimeIntent
    Note over CM: time ops BYPASS 2PC by design
    BUS->>MSC: Update() drains the intents
    MSC->>MSC: SwitchToDeterministic(roster)
    MSC->>DDS: SwitchTimeModeEvent (barrier wall ticks)
    DDS->>SL: every node stops at the SAME wall tick
    end
```

```mermaid
sequenceDiagram
    autonumber
    actor D as Designer
    participant TB as Toolbar / EditorTimeTransportAdapter
    participant DBG as MasterSyncTimeControllerAdapter
    participant MSC as MasterSyncController (editor-local)

    rect rgb(255,240,240)
    Note over D,MSC: PATHS B and C - the EDITOR paths, both LOCAL and DIRECT
    D->>TB: TogglePlayPause
    TB->>MSC: SwitchToDeterministic(empty roster)
    Note over TB,MSC: no intent, no bus, no wire
    end

    rect rgb(255,248,235)
    D->>DBG: breakpoint hit -> RequestPause
    DBG->>MSC: SwitchToDeterministic(empty roster)
    Note over DBG: same call, different caller,<br/>and neither tells the cluster
    end
```

| path | who | shape | ⚠ |
|---|---|---|---|
| **A** ⭐ | ExCon / operator UI → `ITimeControlGateway` → `ClusterMaster` | ⭐⭐ **intents on the bus**, drained by the master, fanned out over DDS with a **wall-clock barrier** | ⭐ **the right shape** |
| **B** ✅ | editor toolbar → ⭐ *(`2026-10-26`, CE-3329 row 21, user: "One facade.")* the ONE facade every host uses, `ClusterTimeTransportAdapter` — ⛔ SUPERSEDED: `EditorTimeTransportFacade` *(the Adapter was retired — `AS-11`; the facade too — DAR design §12m)* | ✅ **FIXED `2026-08-21` (`TM-019`)** — pause/resume/step/scale now **publish through `ITimeCommands`**. ⚠ The direct-call fallback survives for a host constructed without a bus, and is visible in one place each | ✅ path B is path A |
| **C** ⛔ | breakpoint / debugger → `IEngineDebugTimeController` | ⛔ **direct method call**, empty slave roster | ⛔ **STILL OPEN — the last one.** 🔒 `R-126`: this is the one that must go cluster-wide. ⚠ Deliberately left by `TM-106`/`TM-107`: it is entangled with the debugger's rewind, which `W2`/`W5` reshape, and those are the coordinator's |
| **D** ✅ | `AiTracerCoordinator.RequestPause/Continue/StepOneTick` *(BTree · HSM)* | ✅ **FIXED `2026-08-21` (`TM-018`)** — ⛔ they were **virtual NO-OPS** and production built the base class, so a tracer asking the sim to stop did **nothing, silently**. ⭐ Now `EditorAiTracerCoordinator` overrides all three and **publishes intents** ⇒ **path D IS path A**. ⭐⭐ Subclassing is the PRESCRIBED mechanism *(`docs/projects/Hrot/Editor/Hrot.Editor.AiShared.md` §3)*, which also keeps the change out of the frozen `Hrot.Editor.AiShared` | ✅ `AS-9` / `R-67` |

### ⛔⛔ `AS-11` — **a measured duplicate: `EditorTimeTransportFacade`**

📐 `diff` of `EditorTimeTransportFacade` vs `EditorTimeTransportAdapter`: **identical apart from the
name, the accessibility, and three null-guards.**

> ## ⛔⛔⛔ CORRECTED `2026-08-21` — **"only the Adapter is constructed" IS FALSE. BOTH ARE.**
> ⚠⚠ **This row previously read *"Only the Adapter is constructed (`TimeControlStatusBarSection:31`)"*
> and concluded *"the Facade is dead."*** 📐 **Measured — they are built EIGHT LINES APART in the same
> method of `EditorSubsystem.cs`:**
>
> | site | builds | feeds |
> |---|---|---|
> | `EditorSubsystem.cs:3878` → `TimeControlStatusBarSection:31` | **`EditorTimeTransportAdapter`** | ⭐ the **status bar** |
> | `EditorSubsystem.cs:3886` | **`EditorTimeTransportFacade`** | ⭐ the **main toolbar** *(`MainToolbarTimeControlSection`, BATCH-24)* |
>
> ⇒ ⭐⭐ **Neither is dead. There are TWO SURFACES, each with its own copy of one implementation.**
> ⛔ **The word "dead" was the dangerous half** — 📌 it is exactly the premise that CLAUDE.md's
> *"unreferenced is not unintentional"* rule exists to stop, and here it was not even unreferenced.

⚠ **Checked the corpus before saying so** — ⭐ **`docs/` first, then `.dev/`** *(the `2026-08-17` order;
restated by the user `2026-08-21`)*: the `.dev/` record is `.dev/_DONE/main-toolbar-1/` Batch 24, which
introduced the facade for the new toolbar; ⛔ **no record explains why both survive.**

⇒ ⭐⭐⭐ **VERDICT: ROUTE, not delete.** 📌 CLAUDE.md's three-way test decides it —
**duplicate CODE** *(two implementations of one interface ⇒ route)*, ⛔ **not duplicate SURFACE**
*(status bar and main toolbar are different surfaces and BOTH stay)*, ⛔ **not dead** *(both wired)*.
⭐ **Keep the `Facade`** — it is `public` and its null-guards are strictly stronger; **delete the
`Adapter`**; **point the status bar at the `Facade`.** ⇒ **one implementation, two surfaces, no
capability lost.**

---

---

## 5. ⭐⭐⭐ AS-IS — **the WRITE path, and the breakpoint rewind**


```mermaid
graph TD
    subgraph Clock["TIME"]
        MSC["MasterSyncController<br/>Continuous | BarrierPending | Stepping"]
        GT["GlobalTime (ECS singleton)<br/>DeltaTime - TimeScale - FrameNumber"]
        MSC -->|"Update() returns"| GT
    end

    subgraph Kernel["ModuleHostKernel.UpdateInternal"]
        K1["push GlobalTime"] --> K2["ExecutePhase Input<br/>~25 state-mutating systems"]
        K2 --> K3["ExecutePhase BeforeSync<br/>DebugSnapshotProvider captures pre-tick"]
        K3 --> K4["DISPATCH modules<br/>ShouldRunThisFrame ignores dt"]
        K4 --> K5["PostSimulation / Export"]
    end

    subgraph Bp["BREAKPOINTS - a repo rewind"]
        DBM["DataBreakpointManager<br/>_isPaused - pre/post snapshots<br/>_pendingMutations"]
    end

    subgraph Editor["EDITOR - twelve private answers"]
        A1["BlueprintDebugSession._isPaused"]
        A2["IsPausedByDebugger = GetMode()==Deterministic"]
        A3["PerspectiveWorkspaceServices.IsFrozen"]
        A4["ClusterUiCache.IsPaused"]
    end

    MSC --> Kernel
    Kernel --> DBM
    DBM -->|"OnHit: rewind + RequestPause"| MSC
    A2 -.->|"asks MODE - late and wrong"| MSC
    A1 -.->|"asks nobody"| A1
    A3 -.->|"ORs A1 and A2"| A1
    A4 -.->|"observes the WIRE"| MSC
    GT -.->|"ZERO production readers"| A3
```

---

---

## 6. ⭐⭐⭐ FINDINGS — `AS-1` … `AS-14`

| # | finding | 📐 evidence | ⚠ |
|---|---|---|---|
| **`AS-1`** | ⛔⛔ **`GlobalTime.IsPaused` (`TimeScale == 0`) is FALSE while paused.** A pause never touches `TimeScale` | ⭐⭐ **RAIL** `APausedClockReportsZeroDeltaAndYetIsPausedIsFalse` | 🔴🔴 |
| **`AS-1b`** ⚠ **RESTATED TWICE** | ⛔ **NOT "two roles" — that was an overstatement, corrected `2026-08-21`.** 📐 `GlobalTime` has ONE role *(the clock's state)*, and `GetCurrentState()` populates every field that role has. ⭐⭐ **The trap is FIELD-LEVEL:** of its 9 fields, **`DeltaTime`/`UnscaledDeltaTime` describe THE STEP JUST TAKEN**, not a position the clock can be *at* — 📐 **all three `SeedState` implementations read the cumulative fields plus `TimeScale`, and NONE reads a delta.** ⇒ ⛔ **a delta is meaningful ONLY on the instance the kernel pushed this frame**; on a snapshot, a `new GlobalTime()`, or a seeded one it is zero meaning *"no information"*, ⚠ **and the type cannot distinguish that from "halted".** 📌 Same shape for `IsPaused`, which is why it looked plausible: it derives from `TimeScale`, a genuine persistent setting, so it is well-defined everywhere — ⛔ it just means *"the speed knob is at zero"*, not *"the simulation is stopped"* | ⭐⭐ **RAIL** `GetCurrentStateHardCodesTheDeltaToZero…` | 🔴 **a trap for callers.** ⭐ **The rule, not a code change: read `GlobalTime` from the LIVE WORLD, never from the controller** |
| **`AS-2`** ⚠ **CORRECTED** | ⛔ **A pause is a two-phase BARRIER.** `SwitchToDeterministic` enters `BarrierPending`, **not** `Stepping`, and `GetMode()` answers **`Continuous`** for the whole lookahead window. ⭐⭐ **But `DeltaTime` goes to zero on the FIRST frame** *("sim time is logically frozen from the moment SwitchToDeterministic() is called")* | ⭐⭐ **RAIL** `TheDeltaGoesToZeroBeforeTheModeChanges` | 🔴 **`IsPausedByDebugger` is LATE as well as wrong** — ⭐ and this **strengthens** the delta |
| **`AS-3`** | ⛔ **`BlueprintDebugSession._isPaused` asks nobody** | `:1109`, `:920` | 🔴 **the gate that refused the user** |
| **`AS-4`** | ⛔⛔ **the breakpoint pause is a repo-REWIND protocol** — `OnHit`: post ← live; **live ← pre-tick**; halt. Resume: live ← post-tick; drain; advance | `DataBreakpointManager:470-473`, `:495`, `:514` | 🔴🔴 |
| **`AS-5`** | ⛔ **one drain, three production callers, none reachable from any UI** | Q3 + grep | 🔴🔴 |
| **`AS-6`** | ⭐ **the drain system has an exact precedent** — `DebugSnapshotProvider` | source | ✅ |
| **`AS-7`** | ⭐ **cluster-wide time control already exists** — intents + `SwitchTimeModeEvent` over DDS | `MasterSyncController:112-124` | ✅ |
| **`AS-8`** | ⭐ **intra-phase ordering is expressible**, and the scheduler is **phase-generic** *(`Dictionary<SystemPhase, …>`)* | `SystemScheduler:16,46,178-203` | ✅ **adding a phase is 1 enum member + 1 kernel line** |
| **`AS-9`** ⭐ NEW | ⛔⛔ **BTree/HSM "pause" never touches time.** `AiTracerCoordinator.RequestPause/RequestContinue/RequestStepOneTick` are **virtual no-ops**, and production constructs the **BASE class** — `EditorSubsystem:750` — while holding `_bpTimeAdapter` a few lines away | grep: no subclass, no override | 🔴 📌 **`R-67` again** |

---

⭐ **And the findings the time-subsystem sweep added:**

| # | finding | ⚠ |
|---|---|---|
| **`AS-11`** | ✅ **RESOLVED by Batch TM-105.** ⛔ **The old claim *"only the Adapter is constructed"* was FALSE** — 📐 **both are**, eight lines apart in one method *(`EditorSubsystem:3878` Adapter → status bar, `:3886` Facade → main toolbar)* ⇒ ⭐ **two SURFACES sharing one duplicated implementation, not a dead class beside a live one.** ⇒ **ROUTE:** Facade kept *(public, stronger null-guards)*, Adapter deleted, status bar repointed *(`TM-010`)* | ✅ §4 · `TM-010` |
| **`AS-12`** | ⭐⭐⭐ **RESOLVED.** Every node puts its time controller **on the bus the intents live on**; ⛔ **the editor is the only place those are two different objects** *(registry on `_orchestrationBus`, master on `_world.Bus`)* | ⭐ **one line to fix** — §8 |
| **`AS-13`** | ⚠ **CORRECTED by Batch 104.** ⭐ `BP-378` rotted for the **FILTERED** run only *(`TimeControlIntegrationTests` runs, 4/2)*; ⛔ **the FULL single-process run still aborts** — `ClusterOpE2eScriptTests` crashes its host in 2–3 s, and `MAX_ENTITIES × 4–5 nodes` OOMs a shared host. ⭐ **43 classes are green in isolation** ⇒ a **class-at-a-time gate is real** *(quarantine flagged `TM-006`)* | ⭐⭐⭐ §13 |
| **`AS-14`** | ✅ **RESOLVED by Batch 104.** ⛔ Root cause was NOT the settle nor the harness — 📐 **the CGF node is structurally unable to ACK in PRODUCTION** *(it composes past `SharedApplicationBootstrapper` phase 6c, so it holds a `SlaveSyncController` with no translators, yet sits in the lockstep roster)* ⇒ **the master blocks forever**. ⭐ **Fixed:** `TM-002` extracts the translator registration *(shared, not copied)* + `TM-001` makes `Step` **queue-bounded-and-refuse-audibly** instead of silently dropping | ✅ **net now 9/9** — ⭐ `TM-001`+`TM-002` fixed the two reds *(6/6)*, `TM-005` added 3 rails — §13 |

---

## 7. ⭐⭐⭐ THE PROBES — `P1` … `P8`, all run

| probe | verdict |
|---|---|
| **`P1`** — can the restore leave `RequestStep`/`RequestContinue`? | ⭐⭐ **YES, and it must go EARLIER than `BeforeSync`.** 📐 `Input` runs **first** and holds ~25 state-mutating systems, so a rewound repo must be restored **before** it ⇒ ⭐ **a new `PreFrame` phase**, which `AS-8` makes a 2-line engine change. ⭐⭐ **And `_isPaused` must stay TRUE until the restore runs**, because it also selects `ActiveView` |
| **`P2`** — is a repo available where `RunStateSource` is built? | ✅ **YES.** `_kernel = new ModuleHostKernel(_world, …)` *(`EditorSubsystem:661`)* ⇒ **`_world` IS the kernel's live world**, in scope at `:2226`. ⛔ No new plumbing |
| **`P3`** — what is `ClusterUiCache.IsPaused` for? | ⭐ **A REMOTE OBSERVATION, not a local cache.** Fed by `SwitchTimeModeEvent` off the bus *(`:173-181`)* — there is no local object to ask. ⇒ ⛔ **do NOT delete it**; ⛔⛔ **CORRECTED by `T7` — see §15.2**: it stores the cluster's **DECISION**, which is **PROMPT**; `GetMode()` is the LATE reading, so "refine it towards the controller" would have made it worse by 200 ms. ⚠ **And "there is no local object to ask" is FALSE** — all three sites pass one *(§15.4)*. 📌 `R-126`'s "don't cache" is about locally-derivable state |
| **`P4`** — is there a THREADING reason anything is unwritable? | ⛔⛔ **NO.** 📐 The runner is one loop — `while (_running) { Update(dt); DrawWorldAll(); DrawUIAll(); }` *(`SubsystemOrchestrator:105-114`)*; `DataStrategy.Direct` is **`Synchronous`-only and ENFORCED** *(`ExecutionPolicy.Validate:148-157`, called at `ModuleHostKernel:246`)*; async modules run on **leased views** and play back at harvest. ⇒ ⭐⭐ **the UI writes between frames with nothing else touching the live repo** |
| **`P5`** — the BTree/HSM twins | ⛔ **`AS-9`.** Their pause is a UI flag over a no-op coordinator. ⭐ **Good news: no rewind either**, so they are the SIMPLE case once they get a write path |
| **`P6`** ⭐⭐⭐ NEW | **Do modules tick while paused?** ⛔⛔ **YES.** `ShouldRunThisFrame` **never consults `deltaTime`** — a module at ≥60 Hz runs **every frame**, with `moduleDelta == 0` *(`ModuleHostKernel:614`, `:624`, `ShouldRunThisFrame`)* |

### ⭐⭐ `P7` — **"aren't the controller and the world in sync?"** *(user, `2026-08-21`)*

⭐ **Fair question, and "stale" was the wrong word.** 📐 Measured — **three reasons, and only the second
is about sync:**

| # | ⭐ reason | 📐 |
|---|---|---|
| **①** ⭐⭐⭐ **decisive** | ⛔⛔ **THE CONTROLLER DOES NOT RETAIN A DELTA.** There is no `_lastDelta` field: `Update()` computes `scaledDelta` as a **local**, hands it to `BuildGlobalTime`, and nothing keeps it. ⚠ `_pendingStepDelta` is **not** "the last delta" — it is the **pending** step amount, zeroed the moment it is consumed *(`:425-427`)* | ⇒ ⭐ `GetCurrentState()` **cannot** return a real delta — **there is nothing to return.** ⛔ It is not discarding information; the delta only ever lived in the struct the kernel put in the world |
| **②** ⚠⚠ **and they genuinely CAN diverge** | ⛔ **`ModuleHostKernel.SuspendGlobalTimePush()`** *(`:131-134`, guard at `:484`)* — wired in **four** places *(`EditorSubsystem:1034`, `CgfSubsystem:428`, `CgfApplication:176`, `NodeBootstrapper:225`)* into `ReferenceReplayLoadHandler`: **suspended on `PrepareReplay`, resumed on `FinalizeReplay`** *(`:237`, `:246`, `:255`)*. ⇒ **during replay preparation the controller advances while the world's singleton is FROZEN** | ⭐⭐ **and in that window the WORLD is the one telling the truth** — because that is what systems read |
| **③** ⚠ **the singleton has more than one writer** | `TimeSystem:43,124` *(`Fdp.Core`)* · `SimHostNodeBootstrapper:212` · the CarKinem examples — ⛔ **not only the kernel** | ⇒ *"the world's `GlobalTime`"* is **whatever the host last put there**, which is exactly what every ECS system sees |

⇒ ⭐⭐⭐ **The principle is not *"the controller is stale."* It is: READ TIME FROM THE SAME PLACE THE
SIMULATION READS IT.** ⛔ A predicate that reads the controller can disagree with what the frame actually
did — ⚠ **silently, and precisely in the suspend window where nobody would look.**
📌 Same rule as Batch 96's: *a rail must take its input from the same object the UI takes it from.*

---

### ⭐⭐⭐ `P8` — **"shouldn't the CONTROLLER be the read API?"** *(user, `2026-08-21`)* — and it found a HAZARD

📐 **Two measurements first, one of which corrects `P7`'s framing:**

| # | 📐 measured | ⇒ |
|---|---|---|
| **①** | ⛔⛔ **`GlobalTime` is NOT per-view.** `EntityRepository.SyncFrom` copies **five named singletons** *(`SpatialGridData` · `EqsResultPool` · `IEqsTemplateRegistry` · `ICoverProvider` · `INavmeshProvider`)* — ⛔ **`GlobalTime` is not among them.** Snapshots and leased views carry **none** ⭐ *(⚠ SUPERSEDED `2026-10-19`, `CE-3267`: a MODULE'S snapshot now carries the frame's `GlobalTime` as a VALUE — `EntityRepository.CopyClockFrom`, called by the three snapshot providers after `SyncFrom`; ⛔ `SyncFrom` itself still copies none, so a preview's rewind never rewinds the clock. 📌 The gap had a casualty: the EQS memory stage read time 0 — `DESIGN_Sensors_And_Doctrine.md` §5.7a)* | ⭐ **there IS exactly one time per node** ⇒ ⚠ **hiding the storage behind an API is viable in principle** — my earlier "time is per-view" reasoning was wrong |
| **②** | ⭐ **modules never read it anyway** — `Tick(view, moduleDelta)` and `Execute(view, deltaTime)` **pass the delta as a PARAMETER** | ⇒ the singleton serves **main-thread readers against the live world**, not module code |

### ⭐⭐ So why not the controller? — **three reasons, none of them "it is stale"**

| ⭐ | |
|---|---|
| **①** | ⛔ **it does not retain a delta** *(`P7` ①)* ⇒ a controller-façade would have to **store** one — i.e. become a second storage, which is the thing the façade was supposed to avoid |
| **②** | ⭐⭐ **it answers a DIFFERENT QUESTION** — *"what has this node's clock done"*, not *"what did the frame the simulation just ran do"*. ⚠ In the suspend window those diverge, **and both are right about their own question** |
| **③** | ⛔ **it is not the only author** — `TimeSystem` *(`Fdp.Core`)*, `SimHostNodeBootstrapper` and the examples also write the singleton ⇒ the controller cannot be the authority over a value it does not solely produce |

⇒ ⭐⭐⭐ **The model IS "controller produces, kernel publishes, singleton is what the simulation
experienced" — and it is coherent.** ⛔ **What is missing is a NAMED READ API on the view side**, which is
why callers hand-roll `HasSingleton`/`GetSingleton`/`DeltaTime > 0` and get it wrong. 📌 That is `RF-1`
plus a small view-taking helper — ⭐ **a façade over the VIEW, never over the controller.**

### ⛔⛔⛔ AND THE HAZARD THE QUESTION FOUND — **`AS-10`**

📐 **During `PrepareReplay`:** `SetSystemsEnabled(false)` toggles **four named groups** — input, sim,
postSim, lifecycle *(`ReferenceReplayLoadHandler.SetSystemsEnabled`)* — and `SuspendGlobalTimePush()`
stops the kernel writing the singleton.

⇒ ⛔⛔ **The singleton then FREEZES AT ITS LAST VALUE, which may carry a NON-ZERO `DeltaTime`.**
⚠⚠ **So `IsAdvancing` read from the singleton answers TRUE while nothing is advancing** — ⭐ and a
`PreFrame` drain system is **in none of those four groups**, so it keeps running.

| ⭐ the fix, and it is small | |
|---|---|
| ⭐⭐⭐ **the drain gates on its `deltaTime` PARAMETER, not on the singleton** | 📐 `ExecutePhase(phase, _liveWorld, deltaTime)` hands every system the kernel's **real** per-frame delta, ⛔ and the suspension does not touch it |
| ⚠ **residual, and ACCEPTED rather than hidden** | during replay preparation the parameter still reads *advancing* ⇒ a staged edit can be drained into a world replay is about to overwrite. ⭐ **The edit is LOST, not corrupted**, and only if the designer starts a replay between editing and resuming. ⛔ **Named, not fixed** — a guard needs `_globalTimePushSuspended` exposed, which is a kernel API change this slice does not earn |

📌 **This is the second time a "which source?" question has produced a defect** — ⭐ the first was `M-42`.
⚠ **Both were found by asking where a value comes from, not by reading what it is called.**

---

### ⛔⛔⛔ `P6` is the one that changes the design — **and it answers the user's question**

> 🔒 **User:** *"I do not understand how comes that something can be unwritable. The only real reason
> might be threading issues…"*

⭐⭐ **`P4` says the threading answer is NO — there is no race.**

### ⚠⚠ `P6′` — **CORRECTED `2026-08-21`, same day, prompted by the user's question**

⛔ **The first version of `P6` said *"the tick never stops, so a direct write is always overwritten."*
📐 That was measured at the WRONG LAYER.** ⭐ There are two, and only one of them ignores `dt`:

| layer | guards on `dt`? | 📐 |
|---|---|---|
| **module DISPATCH** | ⛔ **NO** — a ≥60 Hz module is dispatched **every frame**, with `moduleDelta == 0` | `ShouldRunThisFrame` never reads `deltaTime` |
| ⭐⭐⭐ **the BEHAVIOUR tick systems inside it** | ✅ **YES** — `if (deltaTime <= 0f) return;` | `BlueprintTickSystem:51` · `BrainTickSystem:111`. ⭐ The brain tick is ONE system carrying both the BTree and HSM arms, so the gate is one line for both paradigms |

⇒ ⭐⭐⭐ **A blackboard variable written by a behaviour is NOT recomputed while paused.**
📌 **And this was already in the corpus** — `Q46` rule `2b`, the user's own `2026-08-19` specification:
*"the brain (cgf) does not tick ANY behavior when `dt=0`."* ⚠ **I re-derived it instead of reading it.**

### ⭐⭐ So the answer is PER RUN-STATE, not one rule

| state | is a direct write overwritten? | ⇒ |
|---|---|---|
| ⭐⭐ **time-paused, no rewind** *(toolbar · stepping — **the case the user hits**)* | ⛔ **NO.** Behaviours are not ticking | ⭐⭐⭐ **write DIRECT — it sticks, and it is visible IMMEDIATELY.** ⛔ No "queued" state needed |
| ⛔ **breakpoint-paused (rewound)** | ⚠ **yes, by the RESTORE** — the live repo holds pre-tick and resume overwrites it *(`AS-4`)* | ⭐ **stage** ⇒ **"queued" is REAL here** |
| ⚠ **running** *(`dt > 0` every frame)* | ⚠ **yes, by the next behaviour tick** | ⭐ **stage** ⇒ **"queued" is REAL here**, and ⛔ **an edit to a COMPUTED variable is inherently a one-tick poke** — 📌 you are editing an output |

⇒ ⭐⭐ **The old refusal sentence — *"the edit would be overwritten by the next tick"* — described a real
mechanism, but only in TWO of the three states.** ⛔ In the third — the one the designer actually uses —
it was simply wrong.

### ⭐ Which SURFACES owe the "queued" affordance — **enumerated**

📐 `search_graph(".*VariableTableModel.*")` → **4 owners**, unchanged since Batch 103's `103c`:

| surface | ⭐ verdict |
|---|---|
| ⭐⭐⭐ **`AiWatchWindow`** *(and `WatchPanelWindow`)* | 🔒 **the design already specifies it** — `Q46` rule **5**: *"a value the user typed is a SEPARATE cache on the row, distinct from the value read through the accessor."* ⇒ **the queued state IS that second cache**, and it resolves on the next `dt > 0` pulse *(rule 2)*. ⛔ **Nothing new to invent** |
| ⭐⭐ **`VariableDetailsSection`** | ⭐ **same row class, same rule 5** ⇒ it inherits the affordance for free. ⚠ **It is the surface the designer edits from**, so it is the one that must not lie |
| ⭐ **`AiVariablesWindow`** | ⚠ **`U-16` retires it** *(`R-54`)* ⇒ ⛔ **do not build the affordance here** — it would cement a duplicate |
| ⚠ **`VariableEditModal`** | ⭐ **the CONFIRMATION, not the display** — it closes on OK, so its job is one sentence *("queued; applies on the next tick")*, ⛔ not a live state |
| ⚠ **`VariablePropertiesModal`** | ⛔ **no** — it edits the DECLARATION, not the value |

⇒ ⭐⭐⭐ **One mechanism (`Q46` rule 5's typed-value cache), two surfaces that render it, one sentence in
the modal.** ⛔ **And it is only reachable in two of the three run states** — in a plain time-pause the
value simply changes.

---

---

## 8. ⭐⭐⭐ WHY IT PRODUCED TWELVE NOTIONS — **the root cause, stated once**

| ⭐ | |
|---|---|
| **①** | ⛔ **there is no READ API.** ① is a raw ECS singleton lookup; every consumer that wanted a *question answered* — *"is it stopped?"* — **invented its own** |
| **②** | ⛔ **the one convenience flag that exists is wrong.** `GlobalTime.IsPaused` is `TimeScale == 0`, and no pause path sets that ⇒ **everyone who tried the obvious thing got a dead flag and wrote their own** |
| **③** | ⛔ **control is not uniform.** Path A goes through intents; B, C and D call methods directly ⇒ **a state change on one path is invisible to observers of another** |
| **④** | ⚠ **two legitimate remote observations** *(⑤)* look like the same kind of thing as the four local guesses ⇒ **"do not cache" gets applied to the wrong ones** |

⇒ ⭐⭐⭐ **The twelve are not carelessness. They are what happens when a subsystem has a WRITE API and no
READ API.**

---

---

## 9. ⭐⭐⭐ TARGET — **the APIs**

```mermaid
classDiagram
    class ISimClock {
        <<interface - READ>>
        +bool IsAdvancing
        +bool IsHalted
        +double TotalTime
        +float TimeScale
        +long FrameNumber
        +HaltReason Reason
    }
    class SimClock {
        <<static - the view-side facade>>
        +Of(ISimulationView) ISimClock
    }
    class ITimeCommands {
        <<interface - WRITE>>
        +Pause()
        +Resume()
        +StepOneTick()
        +SetTimeScale(float)
    }
    class IntentTimeCommands {
        publishes PauseTimeIntent etc.
    }
    class ITimeController {
        <<interface - PRODUCER, unchanged>>
        +Update() GlobalTime
        +GetCurrentState() GlobalTime
        +SeedState(GlobalTime)
    }
    class GlobalTime {
        <<ECS singleton - THE STORAGE>>
        +float DeltaTime
        +bool IsAdvancing
    }
    class ITimeTransportFacade {
        <<interface - UI only>>
    }

    SimClock ..> GlobalTime : reads the VIEW's singleton
    ISimClock <|.. SimClock
    ITimeCommands <|.. IntentTimeCommands
    IntentTimeCommands ..> ITimeController : via the intent bus, never directly
    ModuleHostKernel --> ITimeController : Update()
    ModuleHostKernel --> GlobalTime : publishes
    ITimeTransportFacade ..> ISimClock : reads
    ITimeTransportFacade ..> ITimeCommands : writes
```

| ⭐⭐ the three-way split | |
|---|---|
| ⭐⭐⭐ **PRODUCER — `ITimeController`** | ⭐ **unchanged.** It computes this node's frame time and hands it to the kernel. ⛔ **Nobody outside the kernel calls `Update()`, and nobody asks it questions** |
| ⭐⭐⭐ **STORAGE + READ — `GlobalTime` behind `ISimClock`** | ⭐ **one named read surface**, taking an `ISimulationView` so a caller cannot accidentally ask the wrong world. ⛔ **`IsAdvancing`, never `IsPaused`** |
| ⭐⭐⭐ **CONTROL — `ITimeCommands`, intents only** | ⭐ **paths B, C and D become path A.** ⛔ No direct `SwitchToDeterministic` outside the controller ⇒ 🔒 **`R-126`'s cluster-wide debugger pause comes free**, because the intent already fans out |

### ⭐⭐⭐ 9a. THE READ SIDE, AS IT IS BUILT — **the concrete classes behind `ISimClock`**

> ⭐ §9's diagram above is the **TARGET SHAPE**. This one is the **BUILDABLE SLICE**: every box that
> already exists is drawn as existing, so a proposed class that duplicates one is visible on the same
> page. ⛔ `HaltReason` and `ITimeCommands` are deliberately absent — they are `T6` and `T4`.

| box | file | status |
|---|---|---|
| `GlobalTime` | `FDP/Engine/Fdp.Core/GlobalTime.cs` | **exists** — gains `IsAdvancing`; `IsPaused` obsoleted |
| `ISimulationView` | `FDP/Engine/Fdp.Core/Abstractions/ISimulationView.cs` | **exists, 1171 refs — UNCHANGED** |
| `EntityRepository` | `FDP/Engine/Fdp.Core/EntityRepository.cs` | **exists** |
| `ISimClock` · `SimClock` · `WorldSimClock` | `FDP/Toolkits/Fdp.Toolkits/Time/` | ⭐ **new** |
| `ITimeTransportFacade` | `Hrot/Engine/Hrot.Presentation/Facades/` | **exists, 12 refs** |
| `EditorTimeTransportFacade` | `Hrot/Subsystems/Hrot.Editor/UI/` | **exists — KEPT** |
| `EditorTimeTransportAdapter` | `Hrot/Subsystems/Hrot.Editor/UI/` | ⛔ **exists — DELETED** *(`AS-11`)* |
| `TimeControlStatusBarSection` | `Hrot/Subsystems/Hrot.Editor/UI/` | **exists — REPOINTED** |

```mermaid
classDiagram
    class GlobalTime {
        <<struct>>
        +float DeltaTime
        +float TimeScale
        +double TotalTime
        +long FrameNumber
        +bool IsAdvancing
        +bool IsPaused
    }
    class ISimClock {
        <<interface>>
        +bool IsAdvancing
        +bool IsHalted
        +double TotalTime
        +float TimeScale
        +long FrameNumber
    }
    class SimClock {
        <<static>>
        +Of(ISimulationView) ISimClock
        +Of(EntityRepository) ISimClock
    }
    class WorldSimClock {
        <<readonly struct>>
    }
    class ISimulationView {
        <<interface>>
        +uint Tick
        +float Time
    }
    class EntityRepository
    class ITimeTransportFacade {
        <<interface>>
    }
    class EditorTimeTransportFacade
    class EditorTimeTransportAdapter
    class TimeControlStatusBarSection
    class MainToolbarTimeControlSection

    ISimClock <|.. WorldSimClock
    SimClock ..> WorldSimClock : creates
    WorldSimClock ..> GlobalTime : reads live singleton
    ISimulationView <|.. EntityRepository
    SimClock ..> EntityRepository : casts the view
    ITimeTransportFacade <|.. EditorTimeTransportFacade
    ITimeTransportFacade <|.. EditorTimeTransportAdapter
    TimeControlStatusBarSection ..> EditorTimeTransportAdapter : BEFORE
    TimeControlStatusBarSection ..> EditorTimeTransportFacade : AFTER
    MainToolbarTimeControlSection ..> EditorTimeTransportFacade
```

### ⭐⭐ 9a.1 THE READ SEQUENCE — **why the answer cannot be stale**

```mermaid
sequenceDiagram
    participant K as ModuleHostKernel
    participant C as ITimeController
    participant W as EntityRepository
    participant S as SimClock
    participant R as Caller

    Note over K,W: every frame, unchanged by T1
    K->>C: Update()
    C-->>K: GlobalTime for this frame
    K->>W: SetSingleton GlobalTime

    Note over R,W: the read side
    R->>S: Of(view)
    S->>W: cast view then read singleton
    W-->>S: the instance pushed THIS frame
    S-->>R: ISimClock
    R->>S: IsAdvancing
    S-->>R: DeltaTime greater than zero

    Note over R,C: forbidden by AS-1b
    R--xC: GetCurrentState reports halted forever
```

| ⛔ the two traps this shape exists to avoid | |
|---|---|
| **`M-42`** | ⭐⭐⭐ **`IsAdvancing` is `DeltaTime > 0`, NEVER `!IsPaused`.** 📌 `IsPaused` is `TimeScale == 0` and **no pause path sets `TimeScale`** ⇒ implementing the negation ships the same dead flag under a better name |
| **`AS-1b`** | ⭐⭐ **read the LIVE WORLD'S singleton**, ⛔ never `controller.GetCurrentState()` — that answers *halted* forever |

⚠ **`ISimulationView` has NO singleton accessor** *(measured: `Tick`, `Time`, components, queries,
events — that is all)*. ⛔ **It is not widened.** ⭐ **`SimClock.Of` casts internally**, on the settled
convention: 📄 **`Blueprint_Subsystem_Runtime_Detailed_Design.md` §12.2 — RESOLVED**: *"the
`var repo = (EntityRepository)view;` pattern is the engine convention, not brittle… No commentary or
hedging needed."* ⚠ **A view with no repository behind it reports `Halted`** — ⭐ stated, not silent.

---

### ⭐ `HaltReason` — **why it is stopped, not just that it is**

⭐ `Running` · `PausedByOperator` · `SteppingHeld` · `HeldByBreakpoint` · `NotPublishing` *(replay
preparation — 📌 `AS-10`)*. ⛔ **Derived, never latched.** ⚠ **This is the field that would have made
every one of the twelve notions unnecessary**: each of them existed to answer *"why"*, and `bool` could
not.

#### ✅ 9c. BUILT `2026-08-21` (`T6`, `TM-024`) — **and NOT where §9's diagram put it**

⛔⛔ **No single object can answer this**, which is why the shape above needed deciding rather than
transcribing. 📐 **Measured, three homes considered:**

| candidate home | ⛔ why not |
|---|---|
| **a field on `GlobalTime`** | it is an **unmanaged ECS component**; its size sets `NativeChunkTable` chunk capacity ⇒ **the recorded chunk layout changes** and old recordings stop reading. ⛔ **A migration cost for a diagnostic field** |
| **a member on `ITimeController`** | 📐 **3 production implementers + 4 test doubles** — and ⛔ **the controller cannot answer anyway**: it knows nothing of `NotPublishing` *(kernel)* or `HeldByBreakpoint` *(debugger)* |
| ✅ **a PURE resolver over explicit probes** | ⭐ no layout change, no interface break, and **each arm reads its own authority at the moment of the question** — which is what *"derived, never latched"* actually requires |

⭐⭐ **`HaltReasonResolver.Resolve(isPublishing, isAdvancing, isRewound, isAwaitingStepAcks, isDeterministic)`**
— ⛔ **no optional parameters and no defaults**: a caller cannot silently omit a signal it held, and
that omission is this codebase's recurring defect shape.

##### ⛔⛔⛔ THE PRECEDENCE IS LOAD-BEARING — **`NotPublishing` is checked FIRST, before `Running`**

📌 **`AS-10`:** while the push is suspended the singleton **freezes at its last value, which may carry a
NON-ZERO delta.** ⇒ ⭐⭐⭐ **asking *"is it advancing"* first would answer `Running` while replay
preparation holds four system groups disabled.** ⭐ Pinned by
`NotPublishing_OutranksAStaleAdvancingClock`; ⛔ **reorder those branches and that rail fails.**
⭐ Then: `HeldByBreakpoint` *(the debugger owns the world, even mid-step)* → `SteppingHeld` → `PausedByOperator` → `Unknown`.

##### ⭐⭐ The two probes this earned — **and `AS-10`'s residual is now CLOSED**

| probe | ⭐ |
|---|---|
| `ModuleHostKernel.IsPublishingGlobalTime` | ⚠ `AS-10` called this *"a kernel API change this slice does not earn"* — 📐 **it is smaller than that**: `SuspendGlobalTimePush`/`ResumeGlobalTimePush` were **already public**; only the READ was missing |
| `MasterSyncController.IsAwaitingStepAcks` | distinguishes **mid-step** from **paused-and-idle** — ⛔ both are deterministic mode with a zero delta, so without it they are the same state from outside |
| ✅ **`AS-10`'s residual** | ⭐⭐ **`ResumeAndDrainSystem` now takes an optional `isPublishing` probe and skips while suspended** ⇒ the *"a staged edit can be drained into a world replay is about to overwrite"* hole is **closed, not just named** |

##### ⚠ DEVIATION from §9's `classDiagram`, argued not hidden *(obligation ③)*

⛔ **`ISimClock` does NOT gain `+HaltReason Reason` in this slice.** 📐 Its only implementer,
`WorldSimClock`, holds **just the world** — it cannot see the kernel's publish state, the debugger's
rewind or the controller's step state. ⇒ adding `Reason` there would make it answer `Unknown` **always**,
which is precisely **the silent-default pattern**: a member that looks built, is reachable, and tells
every caller nothing. ⭐⭐ **The resolver is the honest shape until a composition root exists that holds
all three probes** — 📌 and that root is the same one `TM-022` is waiting on.

---

### 9b. ⭐⭐ TARGET — **one pause, one shape**

```mermaid
sequenceDiagram
    autonumber
    actor A as Any actor (toolbar, debugger, ExCon, BTree/HSM)
    participant TC as ITimeCommands
    participant BUS as FdpEventBus
    participant MSC as MasterSyncController
    participant K as ModuleHostKernel
    participant GT as GlobalTime on the live world
    participant R as any reader

    A->>TC: Pause()
    TC->>BUS: PauseTimeIntent
    BUS->>MSC: Update() drains it
    MSC->>MSC: SwitchToDeterministic(roster)
    MSC-->>K: Update() returns DeltaTime = 0
    K->>GT: publish
    R->>GT: SimClock.Of(view).IsAdvancing -> false
    Note over A,R: one path in, one path out.<br/>The cluster fan-out is the SAME intent.
```

⭐⭐⭐ **The property this buys:** ⛔ **there is no way to change time that a reader cannot see**, because
there is exactly one way to change it and exactly one place it is reported.

---

---

> ⚠⚠ **§10 REPLACED `2026-08-21` — taken from the coordinator branch, THAT SECTION ONLY.**
> ⛔ The whole file was **not** merged: the coordinator's copy predates `TM-105`/`TM-106`/`TM-107` and
> would have reverted `AS-11`'s correction, `AS-13`/`AS-14`'s measurements, §9a's diagrams and the
> `T3a`/`T3b` resolutions. ⭐ **The old §10 here was a DRAFT whose `IStagedWrites` shape**
> *(`Stage(write)` · `RestorePostTick()`)* **does not match the interface that actually shipped**
> *(`HasPending` · `IsRewound` · `DrainInto` · `TryGetPending`)* ⇒ theirs is authoritative.

## 10. ⭐⭐⭐ TARGET — **the WRITE side: the drain, and the tick that runs it**

```mermaid
classDiagram
    class GlobalTime {
        <<ECS singleton>>
        +float DeltaTime
        +float TimeScale
        +bool IsAdvancing
    }
    class SimClock {
        <<static, Fdp.Core>>
        +IsAdvancing(ISimulationView) bool
    }
    class ResumeAndDrainSystem {
        <<UpdateInPhase PreFrame>>
        +Execute(view, dt)
    }
    class IStagedWrites {
        <<interface>>
        +Stage(write)
        +bool IsRewound
        +RestorePostTick()
        +DrainInto(repo)
    }
    class DataBreakpointManager {
        -Queue _pendingMutations
        -bool _isPaused
        +DrainPendingMutations(repo)
    }
    class BlueprintDebugSession {
        +TryWriteWorkingStateField(...)
    }
    class RunStateSource {
        <<static>>
        +Resolve(...)
    }

    GlobalTime <.. SimClock : reads DeltaTime
    IStagedWrites <|.. DataBreakpointManager
    ResumeAndDrainSystem --> IStagedWrites : restore-then-drain
    ResumeAndDrainSystem ..> SimClock : only when advancing
    BlueprintDebugSession ..> IStagedWrites : stages, no time gate
    RunStateSource ..> SimClock : reads through
```

```mermaid
sequenceDiagram
    autonumber
    participant K as ModuleHostKernel
    participant D as ResumeAndDrainSystem
    participant Q as DataBreakpointManager
    participant I as Input phase
    participant R as live EntityRepository

    K->>K: push GlobalTime (DeltaTime known)
    K->>D: ExecutePhase(PreFrame)  [NEW - before Input]
    alt DeltaTime == 0
        D--)K: nothing - the edit waits
    else advancing
        opt IsRewound (a breakpoint holds the pre-tick snapshot)
            D--)K: SKIP - the restore is W5, the UI lane's
        end
        D->>Q: DrainInto(view)
        Q->>R: the designer's bytes land
    end
    K->>I: ExecutePhase(Input) - sees the restored, edited state
    Note over I,R: BeforeSync then captures pre-tick WITH the edit
```

⭐⭐⭐ **Why `PreFrame` and not `BeforeSync`:** `Input` runs first and mutates state. ⛔ Draining in
`BeforeSync` would let ~25 Input systems run against a rewound repo.

> ⚠⚠ **CORRECTED `2026-08-21` while building `W1`/`W2`.** ⛔ **The sequence above used to have the drain
> call `RestorePostTick()` and `DrainPendingMutations(repo)`** — ⭐ **neither is on the `IStagedWrites`
> that shipped** *(`HasPending` · `IsRewound` · `DrainInto` · `TryGetPending`)*, and it contradicted
> **§6 of `DESIGN_Staged_Live_Write.md`**, which assigns *"`DrainInto` when advancing, **skip while
> rewound**"* to `W2` and *"move the restore out of `RequestStep`/`RequestContinue`"* to **`W5`, the UI
> lane.** ⇒ ⭐⭐ **the drain does NOT restore.** 📌 The diagram predated the W-task lane split; the seam
> design, the handoff and the interface all agree with each other, so the diagram was the odd one out.

---

---

## 11. ⭐⭐⭐ `AS-12` RESOLVED — **the uniform bus pattern, and the editor's one-line deviation**

### ⭐⭐⭐ `AS-12` — **RESOLVED. There IS a uniform pattern, and the editor is the only node that deviates**

> 🔒 **User, `2026-08-21`:** *"how (what bus) is PauseIntent sent now in cgf/simhost nodes? editor should
> not be different. cgf and editor will need to be almost identical to fulfil the future need of
> debugging on cgf."*
>
> ⭐⭐ **Measured, and the question was the right one.** ⛔ **My earlier "three options with a lean toward a
> bridge" is WITHDRAWN** — a bridge would have invented a mechanism **no node has.**

```mermaid
graph TD
    UI["Any node's UI / debugger / ExCon<br/>publishes PauseTimeIntent"]
    BUS["THE NODE'S ONE EVENT BUS<br/>intents registered here"]
    UI --> BUS

    BUS --> Q{"does THIS node<br/>host the master?"}

    Q -->|"YES - Orchestrator,<br/>or the editor all-in-one"| MSC["MasterSyncController.Update()<br/>drains the intent"]
    MSC --> ACT["SwitchToDeterministic + barrier<br/>fan out over DDS if there are slaves"]

    Q -->|"NO - CGF, SimHost, IG, ExCon"| EG["ClusterOpEgressTranslator<br/>drains the intent"]
    EG --> DDS["ClusterOpRequest over DDS"]
    DDS --> OM["orchestrator: ClusterOpMasterTranslator<br/>re-publishes PauseTimeIntent"]
    OM --> MSC
```

⭐⭐⭐ **ONE intent · ONE bus per node · TWO possible drainers, chosen by the node's ROLE.** 📌 That is
precisely *"a single concept, differently composed"* — ⛔ **there is no second mechanism anywhere.**

### 📐 The measurement, per node

| node | the node's bus | who **publishes** the intent | who **drains** it |
|---|---|---|---|
| ⭐ **Orchestrator** | **`_bus`** — `RegisterAll(_bus)` *(`:111`)* | `ClusterMaster` · `ClusterScenarioPanel` · the replay managers · `ClusterOpMasterTranslator` | ⭐⭐ **`MasterSyncController(_bus, …)`** *(`:146`)* — **the same bus** |
| ⭐ **CGF · SimHost · IG · ExCon** | ⭐ **`HrotNodeContext.EventBus`** *(`HrotNodeBuilder:99`)* — ⭐⭐ **and the time controller is created on it** *(`:109-110`)* | `ClusterTimeTransportAdapter` — CGF gets `_context.EventBus` *(`CgfSubsystem:731`)*, SimHost `OrchestrationEventBus` *(`:262`)* | ⭐⭐ **`ClusterOpEgressTranslator`** *(`:55`, `:63`)* → `ClusterOpRequest` over DDS. ⛔ `SlaveSyncController` drains only `AdvanceFrameIntent` — ⭐ **a slave takes its mode from the wire, by design** |
| ⛔⛔ **EDITOR** | ⛔ **`_orchestrationBus`** carries the registry *(`:686`)* … | *(nothing)* | ⛔⛔ **… but the master is on `_world.Bus`** *(`:715`)* |

⇒ ⭐⭐⭐ **The rule every other node follows: THE TIME CONTROLLER LIVES ON THE BUS THE INTENTS LIVE ON.**
⛔ **The editor is the only place those are two different objects.**

### ⭐⭐ ⇒ THE FIX — **one line, and it is "do what the Orchestrator does"**

| ⭐ | |
|---|---|
| ✅ **DONE `2026-08-21` — `EditorSubsystem:727` now builds the master on `_orchestrationBus`** | 📌 identical to `OrchestratorSubsystem:146`; ⭐ **no new mechanism, no bridge, no second registry.** ⭐ **Verified safe:** the editor has **no reader of `SwitchTimeModeEvent` on `_world.Bus`** *(measured — the only reader anywhere is `ClusterTimeTransportAdapter`, which the editor does not construct)*, so the move orphans nothing. ⚠ **One frame of latency by construction**: `EditorSubsystem.Update` swaps `_orchestrationBus` AFTER `_kernel.Update()`, so an intent published in frame N is drained in N+1 |
| ⭐⭐ **Then paths B, C and D publish intents like everyone else** | ⇒ `TC-3` **unblocks**, and 🔒 **the CGF node gets the same code**, which is the stated requirement |
| ⚠ **and the editor needs NO egress translator** | ⭐ it hosts the master, so it drains directly — ⛔ exactly the `YES` arm of the diagram |

### ⚠ Two smaller findings the same sweep turned up

| ⚠ | |
|---|---|
| **①** ✅ **RESOLVED — `T3a`, and there is NO divergence** | 📐 `SimHostApp.cs:466` is `_eventBus = _context.EventBus;` and `:667` exposes that same field as `OrchestrationEventBus`. ⇒ ⭐⭐ **CGF and SimHost hand the adapter THE SAME BUS**; the apparent disagreement was **a naming artifact — one accessor, two names.** ⛔ Nothing to fix |
| **②** ⛔⛔⛔ **CONFIRMED — `T3b`, and it was a LIVE PRODUCTION DEFECT** | 📐 `OrchestrationEventRegistry.RegisterAll` is called on the Orchestrator's `_bus`, ExCon's two buses, the editor's `_orchestrationBus` — and on `CgfApplication:115`, **whose only caller is a unit test.** ⛔ **Never on `HrotNodeContext.EventBus`**, the bus CGF/SimHost/IG actually publish their intents on. ⚠⚠ **And the failure mode is NOT the "silently does nothing" this row guessed:** `Hrot.ClusterRunner/Program.cs:52` sets `FdpConfig.EnforceExplicitEventRegistration = true`, under which `PublishManaged` **THROWS**. ⇒ ⭐⭐⭐ **pressing pause on a CGF/SimHost/IG toolbar threw `InvalidOperationException`.** ✅ **Fixed:** `HrotNodeBuilder.Build()` now calls `RegisterAll` on the bus it creates, reproduced red first by `Build_NodeEventBus_HasTheTimeControlIntentsRegistered` |

### ⭐ `TimeSystem` *(`Fdp.Core`)* — **LEGACY, not a competing writer**

📐 `grep "new TimeSystem("` ⇒ **one non-test construction: `Fdp.Examples.Showcase`.**
⇒ ⭐⭐ **It is NOT in the HROT path.** ⛔ Correcting an earlier note of mine that listed it among the
singleton's authors: **true across the repo, false for HROT.** ⚠ In HROT the singleton has exactly
**two** writers — `ModuleHostKernel.UpdateInternal` and `SimHostNodeBootstrapper`'s seed.

---

---

## 12. ⭐⭐⭐ THE REPLAY CLOCK — **mapped, and there is NO third authority**

> ⭐⭐ **The good news first:** ⛔ **replay does not have a clock.** 📐 It is a **consumer** of the ordinary
> one plus a **frame index keyed by wall ticks.** ⇒ my earlier *"a third time authority"* caveat is
> withdrawn.

```mermaid
sequenceDiagram
    autonumber
    participant MSC as MasterSyncController
    participant K as ModuleHostKernel
    participant GT as GlobalTime (live world)
    participant REC as RecorderTickSystem
    participant PB as PlaybackTickSystem
    participant PC as PlaybackController
    participant R as live EntityRepository

    rect rgb(238,246,255)
    Note over MSC,R: RECORDING - GlobalTime is READ, never stored as a clock
    K->>GT: publish this frame
    REC->>GT: read TotalWallTicks
    REC->>PC: CaptureFrame(repo, wallClockTicks)
    Note over REC,PC: the recording stores WALL TICKS PER FRAME,<br/>not the clock
    end

    rect rgb(240,255,240)
    Note over MSC,R: PLAYBACK - the ordinary clock is the PLAYHEAD
    MSC-->>K: Update()
    PB->>MSC: GetCurrentState().TotalTime
    Note over PB: cumulative field - VALID on a snapshot
    PB->>PB: targetTicks = recordingStart + TotalTime
    alt gap > 3 frames
        PB->>PC: SeekToWallClockTicks(repo, targetTicks)
    else small gap
        PB->>PC: StepForward(repo) x N
    end
    PC->>R: recorded component data
    end
```

### ⭐ The four pieces, measured

| piece | what it is | ⚠ |
|---|---|---|
| ⭐⭐ **`PlaybackTickSystem`** *(`PostSimulation`)* | ⭐⭐⭐ **the playhead IS `ITimeController.GetCurrentState().TotalTime`** — a **cumulative** field, ✅ **valid on a snapshot** *(unlike the delta)*. Converts it to an absolute tick and seeks or steps | ⭐ **a correct use of `GetCurrentState()`** — worth noting, since the delta use was not |
| **`RecorderTickSystem`** | reads `GlobalTime.TotalWallTicks` to stamp each frame | ⛔ **`GlobalTime` is never RECORDED**, only read |
| **`ReplayProcessManager` · `ReplaySeekProcessManager`** | end-of-replay and seek detection, then ⭐ **`PauseTimeIntent`** — the ordinary control path | ⭐⭐ **replay is controlled by PATH A**, not a private one |
| ⚠ **`ReplayBrowserContext.SandboxRepo`** | ⛔⛔ **a bare `EntityRepository` with NO kernel and NO time controller** | ⇒ it has **no clock at all**; readers guard with `HasSingletonUnmanaged<GlobalTime>()` and fall back — 📌 which is why that guard exists |

### ⛔ `CE-497` — a seek is RELATIVE on the wire and absolute in the playback *(`2026-10-01`)*

⭐ `ReferenceReplayLoadHandler` (`NodeReplaySeek`) converts the cluster's RELATIVE target (0 = recording start) to an absolute wall tick: `ActiveRecordingStartWallTicks + relative`. ⛔⛔ "Seek to the end" is `long.MaxValue` — the handler's own default and what scripts send — and the plain add **overflowed negative**, so `PlaybackController.SeekToWallClockTicks` clamped it to **frame 0**: a seek to the end restored the FIRST frame. 📐 Measured by `ClusterOpE2eScriptTests.RecordAndReplaySeek` (target −8 584 107 341 263 421 530, an empty world). ⭐ The add now **saturates** at `long.MaxValue`, which the playback already reads as "the last frame". 🧪 `ReferenceHandlerTests.ReplaySeek_*` (red-proved).

### ⭐ §12a — AS-BUILT `2026-10-07`: **`SnapAndPause` is the ONE time discontinuity** *(CE-122, behaviors lane, cross-lane)*

🔒 **User, `2026-10-07`:** *"Why a time api should know for what reason it is called?"* · *"The time API should be
consistent and do stuff correctly, not avoid something just because no one is using it at this time."*

| | before | ⭐ as built |
|---|---|---|
| signature | `SnapAndPause(long wallTicks, double simTime, HashSet<int> roster)` | `SnapAndPause(GlobalTime position, HashSet<int>? roster = null)` |
| what it sets | wall ticks + sim time only — ⛔ frame number and unscaled time kept the OLD timeline | ⭐ the whole POSITION: frame number, sim time, unscaled time, wall ticks. ⚠ `TimeScale` is a RATE, not a position — left alone (`SetTimeScale`; the replay freeze/restore owns it around a branch) |
| slave roster | always replaced — the live-branch caller passed an EMPTY set *(a `TASK-T001` TODO)*, so post-branch steps stopped waiting for ACKs | `null` KEEPS the current roster; a roster given replaces it |
| callers | seek (`ReplaySeekProcessManager`), live branch (`LiveBranchProcessManager`), and a use-case wrapper `ResetForLoadedScenario` | ⭐ the same three callers, each saying WHY in its own code: seek, live branch, and the orchestrator's scenario load (`OrchestratorSubsystem` `OnContextLoaded`). ⛔ `ResetForLoadedScenario` DELETED — the clock knows WHERE, never WHY |

⭐ **`2026-10-07` (Q86 S3):** callers outside the clock no longer call it — they ask: `ITimeCommands.SnapTo(GlobalTime)` publishes a `SnapTimeIntent`, which `MasterSyncController.Update` applies FIRST (before pause/resume), one frame after the request. Seek, live branch and the scenario load all go this way.

⭐ The scenario load now jumps the WHOLE cluster to the loaded time, paused (`CE-122`) — ⛔ it was `SeedState`, which
re-anchored the master only and told no slave. Rails: `MasterSyncControllerTests.SnapAndPause_AppliesTheWholePosition_AndLeavesTheTimeScale`,
`…_KeepsTheSlaveRoster_UnlessANewOneIsGiven`. ⚠ The editor still lacks the orchestrator's load handler — owned by the
editor/orchestrator unification question, not this section.

⭐ **`2026-12-10` — CE-4859, "a newly loaded scenario continues the previous run's clock" (unreal-ig) — NOT the product at HEAD.** The loaded time
comes from the node's `scenarios/<id>/Orchestrator.json` (`GlobalContextClusterOpHandler.CommitLoad`). No such file ⇒ a fresh scenario ⇒ sim 0.
⛔ **Nothing writes that file any more** (CE-278 retired the scenario-save op, `6b598b0e4a`). So every editor scenario loads at 0. 📐 Measured in the editor
after a 12 s run: a load from edit, from a running live and from a playing replay each logged `SNAP to SimTime 0.000s`. ⇒ A run that starts at
40.4 s on a long-lived data folder points at a STALE file there. Such a load now logs a `CE-4859` **warning** naming the file. Rail:
`ClusterMasterContextHandlerTests.CE4859_AFreshScenarioLoadedAfterASavedOne_ReportsSimZero`.

⭐⭐ **`2026-10-10` — A FOURTH CALLER: the editor's STOP PREVIEW** *(`CE-3156`, backend lane)*. 🔒 User: *"Stop Preview
does NOT reset time to zero (although the entity state resets to initial state)."* 📐 Stop did two things — the world
rewind (`PreviewClusterOpHandler` → `_liveRepo.SyncFrom(_snap)`) and a PAUSE (`SwitchToDeterministic`) — and neither
is a position: `SyncFrom` does not carry `GlobalTime` (`EntityRepository.Sync.cs:112-123`), and carrying it would not
help, since the kernel rewrites that singleton every frame from the controller's accumulator
(`ModuleHostKernel.cs:496-500`). ⇒ the world went back to its snapshot and the clock stayed where Stop was pressed.
✅ `EditorPreviewController` now captures `GetCurrentState()` on Enter and asks `ITimeCommands.SnapTo(thatPosition)`
on Exit — through the seam above, never a direct call. The pause stays (immediate, `CE-3068`); the snap lands on the
clock's next `Update`, before any pause/resume intent. ⚠ **Editor only.** The cluster twin
(`ReferencePreviewHandler`) has the same shape and the same gap, but there only the master owns the clock — a shared
`IPreviewRewindable` clock participant is the open question, not built here. Rail (system):
`PreviewLifecycleRails.Exiting_preview_returns_the_clock_to_where_the_preview_started`.

### ⚠ Two consequences worth writing down

| ⚠ | |
|---|---|
| **①** | ⭐ **CORRECTED `2026-12-28` (backend, CE-11138):** during a replay / review the kernel does NOT push the clock (`ReferenceReplayLoadHandler.EnterReplayGates` → `SuspendGlobalTimePush`, CE-3329 P3), so the repo's `GlobalTime` is the RESTORED frame's (recorded SIM time); the controller's `TotalTime` is the playhead on the WALL axis (DESIGN_Replay_Time_Axis_And_Review §0). They differ by the paused stretches before the playhead — on purpose. Read world time from `GlobalTime`, the playhead from the controller; never pair the two. ⛔ SUPERSEDED text: ~~During playback the `GlobalTime` in the repo is the LIVE clock's, not the replayed frame's.** ⭐ `TotalTime` is coherent *(it IS the playhead)*, ⚠ **but `FrameNumber` and `TotalWallTicks` are live** — ⛔ **anything correlating `TotalWallTicks` with replayed data would be wrong.** 📐 Not currently done; ⭐ **stated so it stays not done** |
| **②** | ⭐⭐ **`AS-10`'s window is narrower than it looked.** The push suspension and `SetSystemsEnabled(false)` both span **`PrepareReplay` → `FinalizeReplay`** only — ⭐ a bounded **setup** window, ⛔ not the whole replay. `PlaybackTickSystem` is `PostSimulation`, so it is off during that window too and on afterwards |

---

---

## 13. ⭐⭐⭐ THE REGRESSION NET — **it EXISTS, it RUNS, and Batch 104 made it 6/6 GREEN** *(user, `2026-08-21`)*

> ✅ **UPDATE `2026-08-21` (Batch 104, TIME lane).** The net went **4/2 → 6/0** after `TM-001` + `TM-002`,
> then **9/0** with `TM-005`'s added coverage, run three times, **no flake**. ⭐ Both original reds were a
> **FIX**, not a skip. The AS-13/AS-14 subsections below are kept with their **corrections inline** — the
> `2026-08-21` measurements that seeded them, and what Batch 104 then proved.

> 🔒 **User:** *"these changes start to have very big blast radius… the cluster runner has an integration
> test suite where multiple cluster runner subsystems are instantiated in a single process and
> communicating over the network as if on different computers. We should use these to verify if the time
> control during the refactoring still works as it used before."*
>
> ⭐⭐⭐ **Correct, and better than expected — but the first thing I had to check was whether it can run
> at all**, because `BP-378` excludes this suite from every gate.

### ⭐⭐ `AS-13` — **`BP-378` rotted for the FILTERED run; the FULL run still aborts** *(corrected by Batch 104)*

> ⚠ **CORRECTION (Batch 104):** the headline below was true of the **filtered** run only. 📐 The **full**
> single-process run **aborts** — `ClusterOpE2eScriptTests` crashes its host in 2–3 s at both shas, and
> `MAX_ENTITIES (1_000_000) × 4–5 nodes` OOMs a shared host *(engine constant — deliberately NOT capped)*.
> ⭐ **43 classes pass in isolation** ⇒ a **class-at-a-time gate is the real net**; quarantining
> `ClusterOpE2eScriptTests` is flagged `TM-006` *(a finding, not a silent skip)*.

📐 **Measured `2026-08-21`, on this branch:**

```
dotnet build Hrot.ClusterRunner.Integration.Tests --no-restore      → 0 errors, 88 s
dotnet test  --no-build --filter "FullyQualifiedName~TimeControlIntegrationTests"
                                                                   → 4 passed / 2 FAILED, 38 s
```

⇒ ⛔ **No OOM. No hang.** ⭐⭐ **The net the user remembered is available TODAY**, at least per class.

> ⚠⚠ **CORRECTED `2026-08-21` by Batch 104 — the sentence that used to sit here said the full run was
> *untested*. It has now been RUN, twice, and it ABORTS:** 55/250 then a host crash; 83/250 then
> `Test host process crashed : dds_take failed: -3 (BadParameter)`; **14 `OutOfMemoryException`s at
> `EntityIndex..ctor:38`** — `int[MAX_ENTITIES]` plus two ~64 MB `NativeChunkTable` reservations, **per
> `EntityRepository`, per node, 4–5 nodes per harness**, released between classes by nothing.
> ⇒ ⛔ **`BP-378`'s FULL-run claim stands. Only the FILTERED half rotted.**
> ⭐⭐⭐ **And the crash has one name:** run class-by-class, **`ClusterOpE2eScriptTests` aborts the host on
> its own in 2–3 s, reproducibly, at both shas** — every other class completes. **43/72 fully green,
> 15.7 min for all 72.** ⇒ **a class-at-a-time gate is real** — `TM-006` / `TM-007`.

### ⭐ What it covers — **`TimeControlIntegrationTests`, 6 tests over REAL subsystems**

⭐⭐ Drives an `_orchestratorSvc` and a `_simHost` through `MockNetworkFactory` — ⭐ **a real
`ClusterOpRequest` → intent → `MasterSyncController` → DDS → slave round trip**, pumped until settled.

| ✅ | pause ⇒ sim time freezes ⇒ resume ⇒ advances |
| ✅ | multi-cycle pause/resume, every cycle |
| ✅ | ⭐⭐ **`PauseResume_SimHostKernelRestoresMasterTimeController`** — asserts the slave is still a `SlaveSyncController` in `Continuous` after each cycle |
| ✅ | second-cycle pause/step |
| ⛔ | **`PauseStepResume_SimTimeAdvancesByStepAmount`** — *"should have advanced ~3s after 3 steps; actual delta=**1.000s**"* |
| ⛔ | **`MixedSequence_PauseStepPauseStep_AllCorrect`** — *"expected ~2s advance; got **1.000s**"* |

### ⛔⛔ `AS-14` — **the two reds are ONE pre-existing defect: a STEP IS SILENTLY DROPPED** *(ROOT-CAUSED + FIXED by Batch 104)*

> ✅ **RESOLVED (Batch 104).** The hypothesis below — *"the settle is too short or the slave never ACKs in
> the harness"* — was **wrong on both counts**. 📐 The **CGF node is structurally unable to ACK in
> PRODUCTION**: `CgfSubsystem` composes through `HrotNodeBuilder`, bypassing `SharedApplicationBootstrapper`
> phase 6c, so it holds a `SlaveSyncController` with **no translators** — it never hears the pause and never
> ACKs — while the orchestrator's roster *(`OrchestratorSubsystem:303`, `ClusterMaster:327`)* still blocks
> the master on it. ⚠ *"in the harness"* pointed at the wrong place; the harness is faithful. ⭐ **Fixed:**
> `TM-002` extracts phase 6c to `SlaveTimeTranslatorRegistration.RegisterOn` *(shared by both compose paths,
> not copied)*; `TM-001` makes `Step` **queue** behind the ACK guard, **bounded** by `TimeConfig.MaxQueuedSteps`,
> and **refuse audibly** past it — never a silent discard.

📐 `MasterSyncController.Step` *(`:188-195`)*:

```csharp
if (_mode != MasterMode.Stepping) return GetCurrentState();
if (_pendingAcks.Count > 0)       return GetCurrentState();   // ⛔ the step is LOST, not queued
```

⇒ ⭐⭐⭐ **N steps produce ONE step's worth of time.** ⚠ The blocking is **documented and deliberate**
*("Blocked while the previous step's ACKs are still outstanding")* — ⛔ **but the caller gets NO signal
and the request is DISCARDED rather than queued.**

> ⭐⭐⭐ **ROOT-CAUSED `2026-08-21` by Batch 104. The two candidates named here were *"the settle is too
> short"* and *"the slave never ACKs **in the harness**"* — it is the second, and the words *in the
> harness* were wrong: the harness is faithful and the defect is PRODUCTION.**
> 📐 Roster `[1, 400]`. SimHost (1) ACKs. **CGF (400) never ACKs — and never leaves `Continuous`, so it
> never hears the pause at all** *(5 000 ms and thousands of pumped frames, three runs)*.
> ⛔ **`CgfSubsystem` builds its node through `HrotNodeBuilder` DIRECTLY**, and the three slave time
> translators are wired **only** in `SharedApplicationBootstrapper` **phase 6c**, which CGF never runs
> ⇒ the node holds a `SlaveSyncController` **with nothing connected to it**, while `OrchestratorSubsystem:303`
> and `ClusterMaster:327` both keep it in the lockstep roster.
>
> ### ⭐⭐⭐ AND THE ORIGINAL DESIGN SAYS CGF WAS SUPPOSED TO HAVE THEM — **this was a REGRESSION, not a gap**
> 📄 **`docs/designs/time-ctrl-unif/docs/DESIGN.md` §4.4**, the design that PRODUCED
> `MasterSyncController`/`SlaveSyncController`, names the roster in its own heading:
> > **`SlaveLockstepTranslator` (SimHost, IG, **CGF**)**
>
> ⭐ And §3: *"IG, SimHost, and CGF are pure time slaves"*; §5: *"IG, SimHost, and CGF all
> PLL-synchronise directly to the Orchestrator's pulses over DDS"*; §7's rollout lists
> *"(Orchestrator, SimHost, **CGF**, IG)"*.
> ⇒ ⭐⭐ **`TM-002` RESTORES DESIGNED INTENT that the `CgfApplication` → `CgfSubsystem` migration
> (`EAM-M003`) dropped.** ⛔ **It did not invent a capability**, and the earlier framing — inferred from
> the roster filter alone — understated it. ⚠⚠ **This citation was found only after the `docs/designs/`
> import** *(`e2c1348a`)*; ⭐ **the design that answers it had been sitting in `.dev/time-ctrl-unif/`
> the whole time** — 📌 exactly the corpus the `2026-08-21` rule now sends you to first.
> ⚠ **`CgfApplication` DID wire them** *(`:118-119`)* — its only caller is a unit test, so **the working
> copy was the dead one.** ⇒ **phase 6c extracted to `SlaveTimeTranslatorRegistration`, called from both**
> *(`TM-002`)*, **and the silent discard fixed independently** *(`TM-001`)* — ⛔ fixing only the wiring
> would have turned the suite green and left the trap armed for `T4`. 📐 **4/2 → 9/9.**

| ⭐ **PRE-EXISTING — the basis** | ⛔ **no production file under `FDP/…/Time/`, `Hrot.Orchestrator`, `MasterSync*`, `SlaveSync*`, `ClusterMaster` or `ModuleHostKernel` has been touched on this branch.** ⭐ Provable by construction, not by a worktree |
|---|---|

### ⭐⭐⭐ AND WHY THIS MATTERS TO THE REFACTOR — **it gets WORSE, not better**

⛔⛔ **`TC-3`/`TC-4` route the toolbar and the debugger through INTENTS.** ⚠ **Intents can be published
faster than ACKs return** ⇒ **a dropped step becomes MORE likely, not less.** ⇒ ⭐⭐ **`AS-14` is not an
unrelated red to note — it is a HAZARD the control refactor walks into**, and it should be fixed
*before* `TC-3`, or at minimum baselined and re-checked after every step of it.

> ✅ **GUARDED (Batch 104).** `TM-001`'s bounded queue is exactly what absorbs the faster intent
> publication `TC-3`/`TC-4` introduce — a step that arrives while ACKs are outstanding is now deferred and
> released one-per-frame, or refused audibly past the bound, never dropped. ⭐ The hazard is closed *before*
> `TC-3` rather than merely re-checked after it.

### ⭐⭐ ⇒ THE RULE FOR EVERY BATCH IN THIS PROGRAMME

> ⭐⭐⭐ **`TimeControlIntegrationTests` is a GATE ROW from now on**, filtered, with its **before/after
> counts**. ✅ **The baseline is now `9/0`** *(Batch 104: 6 original + `TM-005`'s 3 added)* — ⛔ **was `4/6`
> before Batch 104 fixed `AS-14`.** ⚠ **A new red is a regression the batch caused.**

### ✅ COORDINATOR POST-MERGE VERIFICATION — **the gate row held across the whole refactor** *(2026-08-22)*

⚠⚠ **The gap that prompted this** *(user)*: the rule above made `TimeControlIntegrationTests` a mandatory
gate row, but **`TM-105`–`TM-111` never reported it** — they gated `Fdp.ModuleHost.Tests` + filtered
rails and omitted the one suite that proves the cluster-time invariant. ⇒ this is now enforced generally
by **`CLAUDE.md` gate-contract row 8**.

⭐ **Run by the coordinator after the whole T1–T7 + W1/W2 refactor merged** *(HEAD `c7fb299dd`, vs
pre-refactor baseline `34deca154^`)*:

| what | command | result |
|---|---|---|
| ⭐⭐ **the §13 net**, isolated | `dotnet test …ClusterRunner.Integration…Tests --filter ~TimeControlIntegrationTests --no-build` | ✅ **9 / 0 / 0** — baseline held |
| ⭐ **the cross-node sync invariant**, isolated | `--filter ~SimTimeSyncIntegrationTests` | ✅ **6 / 0 / 0** |
| ⭐ **regression sweep**, 4 cluster/time suites, HEAD vs `34deca154^` | Orchestrator ×2 · `Fdp.ModuleHost.Tests` · ClusterRunner.Integration | ✅ **zero NEW failures** — every red *(6+3+6 + the DDS cascade)* reproduces on the baseline |

⇒ ⭐⭐⭐ **The refactor introduced no cluster-time regression.** The invariant suites are green on merged
HEAD; the skipped gate row was a REPORTING gap, not a correctness one.

---

---

## 14. ⛔ WHAT IS STILL NOT MEASURED — **named, not implied**


| ⛔ | |
|---|---|
| ~~`SlaveSyncController` internals~~ | 🔒 **ruled out of scope by the user** *(`2026-08-21`: "internals of SlaveSyncController should not be important i guess")* — ⭐ its **surface** is in §3 and that is what the design needs |
| ~~the replay clock~~ | ✅ **MAPPED — §10.** There is no third authority |
| ~~**`TC-7`**~~ | ✅ **MEASURED — §15.** Disjoint nodes, different roles ⇒ **not collapsed**; the FOLD was the duplicate and is now one class. ⭐ It also found `HaltReason.Unknown` reachable and a step dropped in the barrier window |

⇒ ⭐ **Nothing on this list is unmeasured any more.** ⚠ The open WORK is `T5`'s remaining pause-notion sites and `T4`'s path C *(debugger → intents)*, both entangled with the UI lane's `W2`/`W5`.

### ⛔ `DEBT-TIME-001` — **the FULL `ClusterRunner.Integration.Tests` suite is UN-GATEABLE** *(pre-existing; coordinator, 2026-08-22)*

📐 The suite **host crashes mid-run** and aborts the remainder ⇒ full-run fail counts swing wildly and
mean nothing *(HEAD 26–74 failed, baseline up to 86 — **the baseline fails MORE**)*:

```
CycloneDDS.Runtime.DdsException: dds_take failed: -3 (BadParameter)
  at Fdp.Network.Cyclone.Services.DdsIdAllocatorServer.ProcessRequests()
  at Hrot.Network.NED.Factory.HostedIdAllocatorServer.RunLoop()
```

⛔⛔ **PRE-EXISTING and NOT time-related** — reproduces identically on `34deca154^`; it is a DDS-allocator
infrastructure fault, not anything the refactor touched. ⇒ ⭐⭐ **Until it is fixed, the time-control
invariant is gated by the FILTERED runs above** *(`~TimeControlIntegrationTests`, `~SimTimeSyncIntegrationTests`)*,
which sidestep the crashing test — ⛔ **the full-suite counts must NEVER be quoted as "verified."**
⚠ **Fixing the DDS crash is its own task** *(Area H, not blocked, not urgent)* — filed so it is not
rediscovered every batch.

⚠⚠ **`104f`'s premise MOVED after dispatch** — `P6′`. ⭐ The affordance is **narrower** than the
handoff says *(two run states, not all three)* and its **mechanism already exists** *(`Q46` rule 5)*.
⛔ **Not an invalidation** — 📌 rule 1: this is FYI for a running batch, and `104f` is *"only if
early"* anyway. ⭐ **If Batch 104 has not started, the coordinator re-stamps under rule 1a.**

⚠ **`RF-4` is LIKELY, not proven.** ⭐ What is measured: the DBM has **only 10 `_isPaused` sites**, all
inside its own protocol, and **every external consumer is display or a per-frame system** — so a
one-frame deferral is invisible **provided `_isPaused` stays true until the restore runs.**
⛔ **What is NOT measured:** whether `BlueprintDebugSession`'s **own** step machinery *(temp
breakpoints, `_nodePointer`, the recorder)* tolerates the DBM resuming a frame later than the session.
⇒ ⭐⭐ **`Q48-E`'s end-to-end rail is what settles it**, and it should be written **before** `RF-4`.

## 15. ⭐⭐⭐ `T7` — **THE TWO REMOTE CACHES, MEASURED. And `P3` was right about the hazard and BACKWARDS about its direction.**

> ⭐ **`TC-7` in §14 was the last unmeasured item.** ⛔ It is now measured, and the measurement
> **reversed** the change `P3` proposed.

### 📐 15.1 What each one actually is — **and no node has both**

| | `ClusterUiCache` | `ClusterTimeTransportAdapter` |
|---|---|---|
| **home** | `Hrot.Orchestrator/Panels/` | `Hrot.Presentation/Adapters/` |
| **role** | broad cluster read-model — **17 fields** *(state, exercises, transactions, heartbeats, episodes…)* | ⭐ **`ITimeTransportFacade`** — the toolbar's 4 read fields **+ the COMMANDS** |
| ⭐⭐ **constructed at** | `OrchestratorSubsystem:161` · `EditorSubsystem:1501` · `ExConSubsystem:298` | `CgfSubsystem:762` · `SimHostSubsystem:263` |
| ⭐ **so, on** | **Orchestrator · Editor · ExCon** | **CGF · SimHost** |

⇒ ⭐⭐⭐ **DISJOINT. No node constructs both** ⇒ ⛔ **they are not a duplicate SURFACE and must not be
collapsed** *(CLAUDE.md's three-way test: this is **duplicate CODE**, not duplicate surface)*.

⭐ **What IS duplicated is the FOLD** — both drained `SwitchTimeModeEvent` with the same four lines
*(paused ← `TargetMode`; scale if `>0`; resume snapshot if `>0`)*. ⇒ ✅ **one implementation:
`ClusterTimeObservation`** *(`Fdp.Toolkits/Time/`, referenced by both projects)*.

### ⛔⛔⛔ 15.2 `P3` CORRECTED — **the latch is PROMPT; `GetMode()` is the LATE one**

> 📌 **`P3` said:** *"it stores **mode**, so it inherits `AS-2` and should be renamed/refined."*
> ⭐ **Renamed: yes. "Inherits `AS-2`": ⛔ BACKWARDS.**

| 📐 measured | |
|---|---|
| `MasterSyncController:340` | the `Deterministic` event is published **at the TOP of `SwitchToDeterministic`** — ⭐ i.e. at the **START** of the lookahead window |
| `UpdateBarrierPending:462-479` | ⭐⭐ **`_totalTime` is NOT advanced**, and it returns `BuildGlobalTime(0f, 0f)` ⇒ **sim time is frozen from that same instant** |
| `GetMode():167` | ⛔ answers **`Continuous`** until the barrier lands — **200 ms by default** *(`TimeConfig:75`)* |

⇒ ⭐⭐⭐ **The event and the freeze turn over TOGETHER.** ⛔ **`GetMode()` is late by the whole window.**
⇒ ⛔⛔ **"Swap the latch for the controller" — the change `P3` implies — would have made the answer
WORSE by 200 ms on every pause.** ⭐ **Rail: `ClusterTimeObservationTests.TheFoldIsPrompt_WhereTheControllersModeIsLate`.**

### ⚠ 15.3 Where it IS ahead — **the slave, and that is correct too**

📐 `SlaveSyncController.DrainModeSwitchEvents:186-204` **DEFERS** a future-barrier event
*(`_pendingBarrierEvent`, `SlaveMode.BarrierPending`)* and applies it when the barrier lands.
⛔ **The UI fold on the same node applies it on ARRIVAL.**

⇒ on **ExCon**, for the window: `IsPaused == true` while the local slave clock still advances.
⭐⭐ **Not a defect — it reports the CLUSTER's decision, which the node is about to snap to.** ⛔ **But it
means the flag is NOT "my clock is stopped"**, and the name said it was.

⇒ ⭐⭐ **`ClusterTimeObservation.PauseRequested`** — *"what did the cluster decide"*.
⭐ For *"is MY time moving, and why not"*: **`ISimClock.IsAdvancing`** *(§9a)* / **`HaltReason`** *(§9c)*.
⚠ `ClusterUiCache.IsPaused` **keeps its name** and forwards — 📌 renaming a read-model property used by
`ClusterScenarioPanel` buys nothing the doc-comment does not.

### ⭐ 15.4 The silent-default check — **`P3`'s "there is no local object to ask" is FALSE**

📐 **All three production sites DO pass a controller**: `_masterSync` · `_timeController` ·
`_slaveSyncController`. ⭐ It is used — for `MasterSimTime`. ⛔ **But it still must not be asked for
pausedness**: `GetCurrentState()` hard-codes a zero delta *(`AS-1b`)* and `GetMode()` is late *(15.2)*.
⇒ ⭐ **not an unused dependency, and `IsPaused` is right not to use it.**

### ⛔⛔⛔ 15.5 THE FINDING — **`HaltReason.Unknown` was REACHABLE, and `T6` predicted exactly this**

> ⭐⭐⭐ **`HaltReason.Unknown`'s own doc, written in `T6`:** *"If this appears in practice, the missing
> probe is the finding."* ⭐ **It appeared. It was.**

📐 **In the barrier window** — publishing ✅ · advancing ❌ · rewound ❌ · awaiting-acks ❌ *(mode is not
`Stepping`)* · deterministic ❌ *(`GetMode()` says `Continuous`)* ⇒ ⛔⛔ **`Unknown`**, for 200 ms after
**every** pause, in **normal operation**.

| ✅ closed | |
|---|---|
| ⭐⭐ **`MasterSyncController.IsPauseBarrierPending`** | the missing probe — `_mode == BarrierPending` |
| ⭐⭐ **`HaltReason.PauseBarrierPending = 5`** | ⛔ **separate from `PausedByOperator`**, because the cluster has not converged and the states differ for diagnosis |
| ⭐ **ordered BELOW `isDeterministic`** | ⛔ once the barrier lands the mode is the better answer — ⚠ **ordering rail: `OnceDeterministic_TheModeOutranksALingeringBarrierFlag`** |

### ⛔⛔ 15.6 AND THE DEFECT IT UNCOVERED — **a step inside the barrier window was DROPPED**

📐 `Step()` refused whenever `_mode != Stepping` ⇒ ⛔ **for the first 200 ms after every pause** — ⭐ which
is **exactly when an operator who just pressed pause presses step.**

⚠⚠ **`AS-14` fixed the ACK guard and left this one**: the deferral queue sat *below* the mode guard.
⇒ ✅ **`BarrierPending` now QUEUES into the SAME queue**, bounded by `MaxQueuedSteps`, released by
`UpdateStepping` on the first frame past the barrier. ⛔ **Refusal past the bound stays audible.**
📌 **Short window ⇒ intermittent loss ⇒ the worst shape**: it would have read as *"step sometimes does
nothing"*.

### ⭐⭐ 15.7 `T6`'s resolver got its FIRST PRODUCTION CALLER — **and it closed a same-node disagreement**

⛔ **Before this, `HaltReasonResolver` was called only by its own tests** — 📌 the `R-67` built-and-unwired
shape, two batches after `AS-9`'s no-op coordinator.

📐 **The Editor hosts BOTH** `ClusterUiCache` *(`:1501`)* **and** `EditorTimeTransportFacade` *(`:3907`)*,
and their pause answers **disagreed for the window**: the cache folds the event *(prompt)*, the facade
read `GetMode()` *(late)*. ⇒ ⭐ **`EditorTimeTransportFacade.Paused` now asks the resolver**, and treats
`PausedByOperator` · `SteppingHeld` · `PauseBarrierPending` as paused.

⚠ **Why not just widen the mode check?** ⛔ Because the resolver is the one place that knows the window
is a pause — ⭐ **widening it at the call site is the silent-default shape this programme keeps hitting.**

### 15.8 ⭐⭐ UML — **what `T7` built** *(obligation ①)*

```mermaid
classDiagram
    class ClusterTimeObservation {
        <<Fdp.Toolkits/Time — NEW T7>>
        +bool PauseRequested
        +float TimeScale
        +long BarrierWallTicks
        +double ResumeSimTime
        +Apply(SwitchTimeModeEvent)
    }
    class ClusterUiCache {
        <<Hrot.Orchestrator — EXISTS>>
        +IsPaused
        +MasterTimeScale
        +MasterSimTime
    }
    class ClusterTimeTransportAdapter {
        <<Hrot.Presentation — EXISTS>>
        +IsPaused
        +TogglePlayPause()
        +Step()
    }
    class EditorTimeTransportFacade {
        <<Hrot.Editor — EXISTS>>
        +HaltReason Reason
        -bool Paused
    }
    class HaltReasonResolver {
        <<Fdp.Toolkits/Time — T6>>
        +Resolve(...)$ HaltReason
    }
    class MasterSyncController {
        <<Fdp.Toolkits/Time — EXISTS>>
        +bool IsPauseBarrierPending
        +bool IsAwaitingStepAcks
        +Step(float)
    }
    ClusterUiCache o-- ClusterTimeObservation : owns 1
    ClusterTimeTransportAdapter o-- ClusterTimeObservation : owns 1
    EditorTimeTransportFacade ..> HaltReasonResolver : asks
    HaltReasonResolver ..> MasterSyncController : reads probes
```

```mermaid
sequenceDiagram
    actor Op as Operator
    participant Fac as EditorTimeTransportFacade
    participant Mas as MasterSyncController
    participant Bus as FdpEventBus
    participant Obs as ClusterTimeObservation

    Op->>Fac: press Pause
    Fac->>Mas: PauseTimeIntent
    Mas->>Mas: mode = BarrierPending, sim time FROZEN
    Mas->>Bus: SwitchTimeModeEvent(Deterministic)
    Bus->>Obs: Apply -> PauseRequested = true
    Note over Mas,Obs: window open ~200 ms.<br/>GetMode() still says Continuous.

    Op->>Fac: press Step
    Fac->>Mas: StepTimeIntent
    Mas->>Mas: QUEUED (was: refused and dropped)

    Fac->>Mas: IsPauseBarrierPending?
    Mas-->>Fac: true -> PauseBarrierPending (was: Unknown)

    Mas->>Mas: barrier crossed -> Stepping
    Mas->>Mas: UpdateStepping releases the queued step
```

---

## 16. ⭐⭐⭐ `T5` — **the pause notions, ENUMERATED and taken site by site**

> ⭐ **`T5` was never one refactor.** ⭐⭐ **This section is the roll**: every production declaration, its
> verdict, and — for the ones NOT taken — why, so the next session does not re-derive it.

### 📐 16.1 The enumeration — **the query, and what it returned**

```
search_graph(name_pattern=".*(IsPaused|IsFrozen|IsStopped|PausedBy|IsHalted).*")
  -> total 98, has_more false
```

⛔ **98 declarations. 20 of them are production and about TIME**; the rest are test doubles, docs nodes,
JSON-options `IsFrozen`, and the `FDP/Examples` standalone loops.

### ⭐⭐ 16.2 The roll

| # | site | verdict |
|---|---|---|
| ① | `GlobalTime.IsPaused` | ✅ **`TM-009`** — `[Obsolete]`; `IsAdvancing`/`IsHalted` added |
| ② | `ISimClock` · `WorldSimClock` · `SimClock.Of` | ✅ **`TM-009`** — the read API itself |
| ③ | `EditorSubsystem.ClockIsHalted` | ✅ **`TM-012`** — routed to `SimClock.Of(_world).IsHalted` |
| ④ | `EditorTimeTransportFacade.IsPaused` | ✅ **`TM-030`** — asks `HaltReasonResolver` |
| ⑤ | `ClusterUiCache.IsPaused` | ✅ **`TM-027`** — the shared fold |
| ⑥ | `ClusterTimeTransportAdapter.IsPaused` | ✅ **`TM-027`** — the shared fold |
| ⑦ | ⭐⭐ **`ExConLogic.IsPaused` + 3 `Master*`** | ✅ **`TM-033` — see 16.3** |
| ⑧ | ⭐⭐ **`SimHostSimulationControlsPanel` · `SimHostMainUI`** | ✅ **`TM-034` — see 16.4** |
| ⑨ | ⚠ **`PerspectiveWorkspaceServices.IsFrozen`** | ⛔ **NOT TAKEN — cross-lane. See 16.5** |
| ⑩ | `IEngineDebugTimeController.IsPausedByDebugger` *(+2 impls)* | ⛔ **path C** — `W5`, the other lane |
| ⑪ | `IBlueprintDebugSession.IsPaused` *(+2)* · `IDataBreakpointManager.IsPaused` · `IMutationInterceptor.IsPaused` · `IAiDebugSession.IsPaused` | ⛔ **the DEBUGGER's pause**, `W4`/`W5`, and `AiShared` is frozen |
| ⑫ | `FDP/Examples` — `MainUI` · `SimulationControlsPanel` · `ShowcaseGame` | ⭐ **legitimately local** — standalone loops with no cluster; ⛔ not notions of the cluster's pause |

### ⛔⛔ 16.3 `ExCon` — **a FOURTH copy of the fold, and three properties NEVER WRITTEN**

📐 **Measured:** `MasterSimTime` · `MasterWallTicks` · `MasterTimeScale` had **no assignment anywhere in
the repo** ⇒ they reported **0 / 0 / 1 forever**, while ⛔ **both `IExConLogic` and
`docs/projects/Hrot/Subsystems/Hrot.ExCon.md` §Properties document them as live readings.**
⭐ Only `IsPaused` was fed, by `OnTimeMode`.

⚠⚠ **And it is why `T7`'s sweep missed it:** `T7` keyed on **`SwitchTimeModeEvent`**; ⛔ `ExConLogic`
folds the **`SwitchTimeModeWireDto`** instead. 📌 **Same message, different type, invisible to the
search** — ⭐ the enumeration above was keyed on the NAME and found it.

⭐⭐ **The values were arriving all along.** The DTO carries `SimTimeSnapshot`, `BarrierWallTicks` and
`TimeScale`; only the mode was being read off it. ⇒ ✅ **`OnTimeMode` now folds the whole message
through `ClusterTimeObservation.Apply(dto.ToEvent())`** and all four properties forward.

⭐ **`SnapshotSimTime` vs `ResumeSimTime`** *(`TM-035`)* — ⛔ **not a redundant pair.** A node that
advances its own clock between events must **not** adopt a pause snapshot *(it would jump backwards by
the barrier window)*; a node with **no clock at all** must, or it can only ever show the last resume.
⇒ ⭐ **two questions, two properties, each with a named caller.**

### ⛔⛔ 16.4 `SimHost` — **the Play/Pause/Step controls were INERT**

📐 `IsPaused` toggled a private field · `StepRequested` set a private flag · **`ConsumeStepRequest` had
no caller anywhere in the repo.** ⇒ ⛔⛔ **pressing Pause on the SimHost panel did nothing, silently.**

⚠ **`AS-9`'s exact shape**, and the reason it read as wired: ⭐ **the `FDP/Examples` `MainUI` has the
identical members and `CarKinemApp` genuinely consumes them** *(`:203`, `:311`, `:324`)*.
📌 **A control looks alive because its twin elsewhere is.**

⭐⭐ **Routed, not deleted** *(CLAUDE.md — `docs/projects/…/Hrot.SimHost.md:252` documents the panel as a
capability)*, ⭐⭐⭐ **and the seam already existed on the node**: `SimHostSubsystem:263` builds a
`ClusterTimeTransportAdapter` for the status bar and **pumps it** *(`:195`)*. ⇒ ✅ **the panel reads and
commands through that same facade.**

| ⭐ the three-way test | |
|---|---|
| duplicate **SURFACE** | ⭐ status bar **and** sim-controls panel — ⛔ **both stay** |
| duplicate/broken **CODE** | ⭐ the panel's private flag ⇒ **routed onto the facade** |
| genuinely **dead** | ⛔ **no** — the design record documents the capability |

⭐ **With no facade the controls render DISABLED**, with a reason. ⛔ Not falling back to the old local
toggle: ⭐⭐ **a visibly dead button is a bug report; a silently dead one is what this fixed.**

### ⛔ 16.5 `PerspectiveWorkspaceServices.IsFrozen` — **NOT TAKEN, and why**

📐 It **is** a time notion — *"is time held by the debugger — a breakpoint pause OR deterministic
stepping"* — and its supplier is `EditorSubsystem:2298`:
`() => (_bpManager?.IsPaused ?? false) || (_bpTimeAdapter?.IsPausedByDebugger ?? false)`.

⭐ **It is `HaltReasonResolver` written by hand**, and routing it would collapse one more notion.
⛔⛔ **But `!= Running` is NOT the same predicate**: it would newly report frozen for `NotPublishing`
*(replay preparation)* and `Unknown`. ⚠ **That is a CONTRACT change to a consumer in
`Hrot.Editor.AiShared` — the frozen area — whose design basis is ruling 15 and the write surface that
hangs off it.**

⇒ ⭐⭐⭐ **STOP-and-report, not a judgement call** *(the lane rule)*. 📄 The proposed shape is above;
**the UI lane owns the decision.**

---

---

## 17. ⭐⭐⭐ STEPPED MODE IS DETERMINISTIC — **the scheduler counts sim time, a step waits for its background jobs** *(CE-3292, R-3035, `2026-10-21`)*

> 🔒 **User, `2026-10-21`:** *"perception must run in simtime, for sure"* · *"determinism is only required in stepped mode … the 10Hz
> and such were meant to be wall clock to ease the CPU"* · (the step wait) *"ok accepted"*.

📐 **Why** (CE-3291/CE-3292, measured on `ua-tank-ammo`, `--mode editor`): two reloads stepped alike drifted, because ① the world tick
(`view.Tick`) counts RENDERED frames — paused 3 s at sim 2.0 s ⇒ perception sensed 70 times; one step ≈ 6 frames — ② a module below
60 Hz is dispatched every `60/Hz` RENDERED frames (`ShouldRunThisFrame`), and ③ an `Asynchronous` module's results land on whatever frame
its thread finishes (harvest checks `IsCompleted`). In stepped mode the number of frames between two steps is the wall clock's.

```mermaid
graph TD
  K["ModuleHostKernel.UpdateInternal — every rendered frame"]
  K -->|"stepped AND dt = 0 (a paused frame)"| H0["async jobs HELD; slow/async modules NOT dispatched"]
  K -->|"stepped AND dt > 0 (a step)"| H1["HARVEST: wait for each async job, then apply it"]
  H1 --> D1["DISPATCH: a slow module runs when the step crosses its sim-time slot (10 Hz = every 0.1 s of sim time)"]
  K -->|"continuous (live play)"| L["slow module: every 1/Hz s of WALL CLOCK from its dispatch (CE-3427 C-1); async harvest when done"]
  K -->|"sim time went BACK (load, Stop)"| E["new epoch: slots and accumulators reset; older jobs' results DISCARDED"]
  D1 --> M1["EqsModule (perception, 10 Hz)"]
  D1 --> M2["NavigationSolverModule (10 Hz)"]
  D1 --> M3["Traffic (20 Hz)"]
  D1 --> M4["any legacy Tier-slow module (SlowBackground by default)"]
```

*What the picture shows that the prose hid: the rule is by POLICY (asynchronous, or below 60 Hz), not a list of modules — a legacy
`Tier` module is `SlowBackground` by default (`IEcsModule.Policy`) — and live play takes none of the stepped edges.*

```mermaid
sequenceDiagram
  participant M as Master clock
  participant K as Kernel
  participant J as EqsModule job (worker)
  M->>K: step N (dt = 1/60, crosses a 0.1 s slot)
  K->>J: dispatch on the snapshot of step N
  loop paused frames (any number — the wall clock)
    M->>K: dt = 0
    K-->>J: job HELD even if finished
  end
  M->>K: step N+1 (dt > 0)
  K->>J: wait until done (bounded by the run's own timeout)
  J-->>K: results applied at step N+1's harvest — every run, same step
  M->>K: load / Stop snaps sim time back
  K->>K: epoch + 1 — a job from the old epoch is discarded at harvest, never applied
```

*What it shows: the result of a job lands at the first STEP after its dispatch — never on a paused frame — so the step it lands on does
not depend on how long the pause was. That is live play's minimum latency (one frame); live play only lands later when a job overruns.*

```mermaid
classDiagram
  class ModuleHostKernel {
    -bool _steppedFrame
    -bool _advancingFrame
    -double _frameSimTime
    -double _lastFrameSimTime
    -int _timelineEpoch
    -ShouldRunThisFrame(entry) bool
    -HarvestEntry(entry)
  }
  class ModuleEntry {
    +long LastRunSlot
    +int DispatchEpoch
    +float AccumulatedDeltaTime
    +int FramesSinceLastRun
    +long LastDispatchTimestamp
  }
  ModuleHostKernel "1" o-- "*" ModuleEntry
  class ITimeController {
    +GetMode() TimeMode
  }
  ModuleHostKernel --> ITimeController : stepped = Deterministic
```

| ⭐ the rule | where |
|---|---|
| **stepped** = `ITimeController.GetMode() == Deterministic`; **advancing** = `dt > 0` | the kernel, once per frame |
| a slow (< 60 Hz) or asynchronous module, stepped: dispatched only on an advancing frame; a slow one when `floor(simTime / period)` differs from its last run's slot | `ShouldRunThisFrame` |
| an asynchronous job, stepped: harvested only on an advancing frame, after waiting for it | the harvest phase |
| sim time goes back ⇒ epoch + 1, every slot and accumulator reset; a job dispatched in an older epoch is discarded at harvest | the kernel, once per frame |
| **perception's clock is `GlobalTime.FrameNumber`** (counts steps; reset by the load/Stop snap) and every perception system skips `dt = 0` | `DESIGN_Sensors_And_Doctrine.md` known-rot (CE-3292) |

### ✅ §17 AS-BUILT (`2026-10-21`, CE-3292) — and what it measured

| built | where | rail (red-proved) |
|---|---|---|
| stepped/advancing per frame; slot cadence; harvest held to the step and waited for; epoch on a clock going back, older runs discarded | `ModuleHostKernel` (`_steppedFrame`, `SlotOf`, `WaitForRun`, `_timelineEpoch`, `ModuleEntry.LastRunSlot/DispatchEpoch`) | `ModuleHostKernelTimeTests.Stepped_*` ×3 (red with stepped mode off) · `TheClockGoingBack_*` (red with the discard off) · `Continuous_TheCadenceStaysFrameCounted` |
| perception's clock = `GlobalTime.FrameNumber` (`PerceptionClock.Now`) at every `LastSeenTick` writer and reader; the EQS solver skips dt = 0 | solver, acoustic seed, threat evaluation, squad merge, `LookNodes`, `PostureNodes`, `VehicleFightFromCoverNodes`, `KnownCombatants`, the editor's perception layer | via the live measurement below |
| ⭐ **found while measuring:** the sound ring (a node singleton) outlived a load — every fresh sensor heard the PREVIOUS runs' shots, and each reload heard more. A clock going back now starts a new timeline in the ring; a short sound's mishearing is seeded by its place in the timeline, not the node-wide serial | `SoundEmissionRing.Tick/FirstOfTimeline`, `AcousticPerception.HearRing` | `SoundEmissionRingTests.CE3292_*` (red with the marker removed) |

⭐ **`2026-10-22` (CE-3316, backend) — the stepped rules across a CHECKPOINT:** `ModuleHostKernel.SlotRunInFlight` (a slot-paced background run
dispatched and not yet harvested) — the recorder writes a checkpoint only on a step where it is false; `ResumeSlotsAfterRestore()` — the next
clock snap, when it is a checkpoint restore, sets each slow module's `LastRunSlot` to the restored time's slot instead of `MinValue` (a load and
a dry-run exit unchanged). 📄 [restore design §1l](../DESIGN_Checkpoint_And_Dry_Run_Restore.md).

⭐ **`2026-11-05` (CE-4158, backend) — the step's wait never needs the caller's synchronisation context.** `WaitForRun` blocks the stepping
thread on the module's `ExecuteModuleSafe` task; that task's two awaits (`Task.WhenAny(tick, delay)`, `await tick`) had no `ConfigureAwait(false)`,
so a step taken under a `SynchronizationContext` (xUnit's, `MaxParallelThreads = 4`) posted the continuation back to a context whose threads were
all blocked in `WaitForRun` ⇒ the full `Hrot.ClusterRunner.Integration.Tests` batch hung after ~35 tests (hang dump: three test threads in
`WaitForRun`, idle pool). Both awaits now carry `ConfigureAwait(false)`, like every other await in the kernel. Rail:
`ModuleHostKernelTimeTests.CE4158_ASteppedWait_DoesNotNeedTheCallersSynchronisationContext` (a context that never runs what is posted to it).

⭐ **`2026-11-10` (CE-3427 C-1, backend, user decision) — LIVE play paces a slow module by WALL CLOCK, as §17's quote meant.** Frame-counted
(`60/Hz` rendered frames, counted from the HARVEST) a 120 ms EQS run then waited 230 ms more: 2.9 runs/s for a 10 Hz policy. Now
`ShouldRunThisFrame` dispatches when `1/Hz` s have passed since the module's last DISPATCH (`ModuleEntry.LastDispatchTimestamp`) ⇒ 7.1
runs/s, 2.2× the sensor solves ([scale rig §7.2](../DESIGN_Scale_Rig.md)). Switch: `ModuleHostKernel.SlowModulesByWallClock`, taken from
`FdpConfig.SlowModulesByWallClock` — OFF by default (a test drives frames unpaced, and must not depend on machine speed), ON in the live
process (`Hrot.ClusterRunner` `Program.Main`: every node and the editor; `FDP_SLOW_WALLCLOCK=0` bisects). Stepped mode is untouched (the
slot rule is checked first). Rails: `ModuleHostKernelTimeTests.Continuous_WallClockCadence_RunsOncePerPeriodFromItsDispatch` (red-proved),
`Continuous_TheCadenceStaysFrameCounted` (the off default).

📐 **Measured** (`ua-tank-ammo`, `--mode editor`, 15 Hz HTTP steps, three loads in one process, cuts every 5 s to 30 s): before — the first
load played a different story and reloads drifted; after — **behaviour identical at 6/6 cuts in all three pairs** (every position, every
health, every shot). Byte-identical components still differ only in labels (`SopInstanceId`, route/trajectory handles) and — fixed last —
the heard positions.

⭐ **DESIGNED `2026-10-21` → [`DESIGN_Paused_And_Stepped_Execution.md`](DESIGN_Paused_And_Stepped_Execution.md)** *(CE-3293, R-3036: every system declares
whether it runs on a paused frame; a step-only system's plain event read returns every event since the previous step).* ⛔ The item below is
the problem statement it settles — not built yet.

⚠ **OPEN (not built — a decision for the user): event visibility across paused frames.** An event is visible the frame after it is
published. In HTTP stepping that is a paused frame, in paced stepping the next step ⇒ a dt-gated consumer (`HsmRunner`'s sensor events in
the brain tick) misses events in HTTP stepping, and a consumer that stamps "now" stamps differently in the two. Determinism holds WITHIN
one way of stepping; live (paced) vs scout (HTTP) can differ in event timing.

⛔ **Rejected:** sim-time cadence in LIVE play (the CPU cost would follow the time scale — the user: the rates are for the CPU) · the
world tick counting steps (`ScenarioLoadStep:214` and the replication timeouts need it to move while paused) · synchronous background
modules always (live play loses its threading) · harvest on paused frames (a finished job would land BEFORE step N+1's early phases or AT
its harvest depending on the pause length).

### 17.x ⭐⭐ AS BUILT — a step's result never depends on the WALL CLOCK: two more rules *(F-3, CE-4503, `2026-11-13`; [status](batches/STATUS_Windows_Findings.md))*

📐 Measured: the stepped 1 000-man run (240 steps, every switch off) gave one world at 1 thread and another at 4 / 8 — repeatable at a fixed
thread count, so not a race in the sense of a lost write: the thread count changed the PACING, and two things listened to the pacing.

| rule | the defect it removes | where |
|---|---|---|
| ⭐⭐ a module run dispatched on a STEPPED frame is awaited whole — no wall-clock timeout, nothing discarded, no timeout counted by its circuit breaker (an overrun is reported once); continuous play keeps the hang guard | the step's harvest waited, but the run's own timeout (100 ms for the navigation solver) abandoned it underneath — "Task abandoned" on a loaded machine | `ModuleHostKernel.ExecuteModuleSafe(deterministic:)` · rail `PausedAndSteppedExecutionTests.F3_…` |
| ⭐⭐ an `EveryFrame` system (it runs on paused frames too) must compute on a paused frame EXACTLY what the next step reads — one pass exact, before any reader of the frame | `UnitCentroidSystem` placed units in query order (a platoon averaged last pass's squad centres) and ran mid-frame, after systems that read unit positions: how many paused frames fell between two steps — the wall clock's — changed what a step read | `UnitCentroidSystem` (sub-units first, Input phase) · rail `SquadCoordinationSystemTests.F3_…` |
| ⭐ the gate compares runs only at the same sim time (a different step count exits 2, loudly) | a run that took one more step (Windows V-4) would read as a state difference | `scripts/stepped-hash.py` |

⭐ The gate: `stepped-hash.py --chunk 40` — 6 runs at 1 / 4 / 8 threads, STATE EQUAL with every switch off AND with every phase on
(`HROT_PARALLEL_SIM=1`). ⚠ A paused preview entry that slips one step (Windows V-4) does not reproduce on Linux (32 runs, all 240 steps).

⭐ **The paused entry takes ZERO steps — checked by the gate itself** *(CE-4570, X-4, `2026-11-14`)*. After `/preview/enter {startPaused}`
the gate waits a second of real frames and FAILS the run if the world's clock is not at 0 before the first `/sim/step`. A slipped step is
then named as the ENTRY's, never mistaken for a step of the run (`scripts/stepped-hash.py`). 📐 Linux: still not reproduced, 0 extra steps
in 49 runs (both kernels). ⏳ Windows V-4 measured it with the switch off, always: the next Windows run of the gate localises it. Read, not
proven: `POST /sim/step` decides "from edit" with the time facade's mode and "in preview" with the preview adapter, two readers that may
disagree for a frame (status D-X4a).

### 17.x2 ⭐⭐ The step waits for its background jobs BEFORE ITS FIRST PHASE *(CE-15050, `2026-12-31`, drone; build-state: BUILT)*

📌 Found by aero: `ir-traffic-accident` passed or failed from run to run, the runs already different at 60 s. Not every job hands its result
back in the command buffer the harvest applies: SUMO leaves its cars in a queue, its session in a field and the pedestrians it gave up in
another queue, and the **Input** phase reads all three. The wait stood at the harvest, after Input, so Input read a job still running. This
is the row "not measured: the `TrafficRuntime` queues" of 17.y.

```mermaid
sequenceDiagram
  participant K as Kernel, step N+1
  participant J as Traffic job of step N (worker)
  participant I as Input phase (TrafficMirror, Panic, Handover, Bodies)
  Note over K,I: before: Input, then the wait, then the harvest
  K->>J: wait until done (NEW place)
  J-->>J: cars, session and conversions are all written
  K->>I: Input reads the queues (complete, whatever the wall clock)
  K->>K: harvest applies the command buffer (place unchanged)
```

*What it shows: only the WAIT moved; what the job wrote to its command buffer still lands at the harvest. The step waits as long as before.*
Stepped mode only; live play never waits. ⛔ Rejected: a wait inside the traffic code (the next module with a side queue would forget it).

### 17.y ⛔ CE-4794 — why a verify run is not bit-repeatable (measured) *(coordinator, `2026-12-01`; build-state: READY-TO-BUILD — the lean (b) APPROVED, R-4308, 🔒 user `2026-12-01`: *"Otherwise approved"*; ③ BUILT `cf600bb02c`)*

**Why here:** this section owns R-3035's rule *"a background job is waited for and applied at the next step"*. CE-4794 is three places
where a result reaches the simulation **outside** that rule. `DESIGN_Scenario_Regression.md` §15 and training data-and-rules §46 point here.

**Tool used.** A per-frame probe, uncommitted: in `ModuleHostKernel.UpdateInternal`, the world's per-type content hash before and after each kernel
frame, with a step/paused flag. A marker was added at the bake commit and the training polls. Two `--verify` runs per scenario at 1 thread
(`HROT_PARALLEL_SIM=1`, kernel 3) were diffed step by step. The graph queries were `search_graph name_pattern=".*(Async|Pending|Worker|Job)[A-Za-z]*$" label=Class`
and `search_code "IsCompleted"` (94 results, 128 matches; `check_index_coverage` is not available, so this is not proven complete). Grep was
used for `Task.Run|IsCompleted|TryDequeue`, `RunMode.Asynchronous|SlowBackground`, `\.SimulationTick` and `view.Tick`.

**Measured:**
① **In a verify run the sim kernel never takes a paused frame between two steps.** Every paused frame comes before step 1 (192 vs 159,
176 vs 176, 77 vs 69). The director's `WaitFrames` (`DirectorRunner.cs:984`, `:1017`) hold only the director's frame. R-3038 holds.
② **The kernel's async modules are already pinned.** These are EQS 10 Hz, NavigationSolver 10 Hz and Traffic 20 Hz (`ModuleHostKernel.cs:743`, `:1077`,
`:1400`). On `ua-tank-ammo` all component types are equal for 1 883 steps (about 188 slots of each 10 Hz module). The first difference is at the bake commit below.
③ **The first difference is always a result that landed at a step the wall clock chose:**

| scenario | first differing step | what landed, run A / run B | mechanism |
|---|---|---|---|
| `test-macro-insert` | 180 (t 3.0), `BlueprintBlackboard1024` of the trigger, bytes 584–599 | the inserted instance's GUID, kept in `InsertMacroState.GuidLo/Hi` (`MacroVerbs.cs:79`) | `MacroInsertion.cs:31` derives it from `insert:{index}:{world.SimulationTick}`. `SimulationTick` counts every kernel frame, paused frames included (`EntityRepository.cs:349`). At step 180 it read 373 in one run and 340 in the other: 192 vs 159 paused frames before step 1 |
| `ua-tank-ammo` | 1884, `NavigationCorridorMuscle` → `SensorContactList`, `EqsCognitiveBuffer` → `TargetMemory` | the obstacle bake committed at t 31.4167 / 31.4000, and again at 53.4167 / 53.4833 | `StaticObstacleBakeSystem` (`EveryFrame`) waits 0.5 s of WALL clock (`StaticObstacleBake.cs:219-227`), bakes on `Task.Run` (`:274`) and commits on the first frame it finds `IsCompleted` (`:198`, `:341`). The commit publishes the new `TerrainWorld`, the navmesh and the cover provider (`TerrainResidency.cs:688-700`). Then `NavigationExecutionSystem` sees the tile `ChangeSequence` move and replans (`NavigationExecutionSystem.cs:189-190`, `:336-346`). Sight and EQS read the new world |
| `tr-episode-late-join` | 726, the trainee's components; later `Restless`, `SensorContactList` | the check-in wait landed at t 12.0333 / 12.0167, the spawn at 12.0833 / 12.0667 | `TrainingFlow` polls its service task each frame (`TrainingFlow.cs:150`, `:171`). `DeployProcessorSystem.PollValidations` polls `ValidateCheckInAsync` (`DeployProcessorSystem.cs:477`, `:486`). The man spawns one step later. The small sim-time differences reported earlier are this one-step shift |

```mermaid
graph TD
  subgraph FRAME["kernel frame (sim thread), one step per frame in a verify run"]
    K["ModuleHostKernel.UpdateInternal"]
    SOB["StaticObstacleBakeSystem (EveryFrame, BeforeSync)"]
    DPS["DeployProcessorSystem.PollValidations"]
    MI["MacroInsertion.Request / AmbienceVerbs.Request (brain step)"]
    NES["NavigationExecutionSystem / perception / EQS (readers)"]
  end
  TF["TrainingFlow.Tick (editor frame, per seat)"]
  W1["worker: BakeObstacles (Task.Run)"]
  W2["thread pool: training service calls"]
  WM["worker: EqsModule / NavigationSolver / Traffic"]
  ST["world.SimulationTick (counts paused frames)"]
  K -->|"slot step N: dispatch"| WM
  WM -->|"step N+1: WAITED, then harvested"| K
  SOB -->|"0.5 s WALL debounce, then start"| W1
  W1 -.->|"commit on the frame IsCompleted is first true"| SOB
  SOB -->|"TerrainWorld + navmesh ChangeSequence + cover"| NES
  TF -->|"WaitCheckInAsync / calls"| W2
  W2 -.->|"polled IsCompleted"| TF
  TF -->|"deploy request"| DPS
  DPS -->|"ValidateCheckInAsync"| W2
  W2 -.->|"polled IsCompleted, then SpawnTrainee"| DPS
  ST -.->|"key of the derived GUID"| MI
  linkStyle 2,3,6,9,10 stroke:#d33,stroke-width:2px
```

*What the picture shows that the prose hid:* the kernel's own background modules have a step-pinned return edge (dispatch at N, waited at
N+1). The red edges have none: the step that reads their result is chosen by the wall clock (a debounce, a worker finishing) or by how
many frames ran before step 1. Nothing in the frame waits for them.

| the lean rests on | code: how it IS | design: how it was MEANT to be |
|---|---|---|
| the verify run has no paused frame between steps | ✅ probe ① · `DirectorRunner.cs:984-1017` | ✅ R-3038 / Paused & Stepped §10 F1 |
| kernel async modules are deterministic in stepped mode | ✅ probe ② · `ModuleHostKernel.cs:743`, `:1077`, `:1400` | ✅ §17, R-3035 |
| the obstacle bake's commit step is chosen by the wall clock | ✅ probe ③ (marker at the commit) · `StaticObstacleBake.cs:198`, `:219-227`, `:274` | ⚠ R-244 allows the wall debounce *because it "decides nothing the simulation computes"* (Peek & Fire §9.2). Damage, craters, trees, minefields and decks were added later (UTM §8.5 #4, CE-4591, CE-4603, CE-4624, CE-4692) and keep that debounce. Their commits now change the navmesh, sight and cover, with no lifecycle gate (R-243 gates only an obstacle entity). ⇒ **the exemption's premise no longer holds** |
| the training check-in lands at a step the wall clock chooses | ✅ probe ③ (markers) · `TrainingFlow.cs:150-177`, `DeployProcessorSystem.cs:486` | ⚠ data-and-rules §12 A-2 / FL-1: *"polled in the tick, never awaited"*, a hot-path rule. ⛔ searched: no rule pins the landing step in a verify run. CE-4791 froze the clock and the ids, not the landing |
| the frame counter keys a runtime GUID | ✅ `MacroInsertion.cs:31`, `AmbienceVerbs.cs:163` · `BehaviorFrame.cs` doc: `SimulationTick` advances while paused | ✅ R-3035: *"its clock the sim step (`GlobalTime.FrameNumber`), not the rendered frame"* · Scenario Entity Keys G2: a macro's identity is *"the same on every node and every load"* · precedent `PerceptionClock.Now` |
| the classic `stepped-hash.py` is blind to these, not immune | ⛔ assumed: its `_settle` waits 2 frames (`stepped-hash.py:68-80`), never a bake or IO. Its scenario (scale-rig city) is inferred to have no damage, training or runtime insert. Not measured | ⛔ searched, none found |
| the proven solution for this problem class | lockstep engines, and this kernel's CE-3292, pin async work to the tick: submit at tick N, consume at N+k, block if late. Ids come from the tick or a sequence, never the wall or the frame | adopt for Deterministic mode only. Live play keeps the wall cadence (R-3035, CE-3427 C-1: the rates are for the CPU) |

**Blast radius (the frame-polled background results that reach sim state).**
- Unpinned, and the cause of CE-4794:
  - `StaticObstacleBakeSystem`, every rebake: obstacles, damage, craters, felled trees, minefields, decks, overlay.
  - `TrainingFlow` (wait and calls) → `DeployProcessorSystem.PollValidations`.
  - Frame-tick keys: `MacroInsertion.cs:31` and `AmbienceVerbs.cs:163`. Also `MacroExpansionSystem.cs:142`, a 3 000-frame failure timeout.
- Pinned already: the kernel async modules (CE-3292). The LLM commander (`CommanderHoldsClock`, CE-4679).
- Load-gated, before step 1: the terrain load, the load-time obstacle bake (R-243), `ScenarioLoadStep`'s frame wait (§17 rejected list).
- Not sim state: replay I/O (`AsyncRecorder`, `FramePrefetcher`), presentation (`BackgroundMeshBuild`, `StagedPresentation`), editor UI polls.
- The `TrafficRuntime` queues: measured `2026-12-31`, unpinned at the Input phase, fixed (17.x2).

**Live play:** this is not a live-play defect, because continuous play is not required to repeat (R-3035). It affects every **Deterministic** run (R-4218): verify (preview or `"live"`), manual stepping, Run-to and filming. A filmed take with a crater, a late joiner or a runtime macro insert does not repeat today (R-3038).

**Decision (lean, for the user):** use option **(b) as ONE seam, extending CE-3292's rule beyond the kernel modules.** In Deterministic mode, a
frame-polled background result is applied on the first step after the step that submitted it, and is waited for if it is not ready. Its
scheduling delay counts sim time, not wall time. Paused frames hold it, except while a load is gating (R-243, R-244 unchanged there). Adopt
it at the bake commit, the two training polls and the deploy poll. Separately, key `MacroInsertion` and `AmbienceVerbs` (and the macro
timeout) on `GlobalTime.FrameNumber`, as `PerceptionClock` does.
**Cost:** a bake measured 25–36 ms, two per `ua-tank-ammo` run, so under 0.1 s on a run of about 45 s. The training calls are in-process. **Affects:** Deterministic runs only.
**Rejected:**
- (a) the verifier waits for outstanding work. It cannot see these tasks, which are private fields of systems. Waiting between frames does not fix which step reads the result.
- Excluding the types from the hash. That hides a real divergence (R-4277).
- A synchronous bake always. That is a live hitch, against R-244's reason.
- A fixed k > 1. It is extra latency with no benefit over k = 1, which the kernel modules already use.
**Design docs checked:**
- §17 / R-3035: applies. It is the rule, and the kernel built it only for modules.
- Peek & Fire §9.2 / R-244: its premise is overtaken (row above). A `known-rot` note belongs there once the user rules.
- Terrain Import UTM §8.5 #4: it reused the debounce unchanged; it is the origin of the unpinned commit.
- Training data-and-rules §12 A-2 / FL-1: the poll is right for the hot path. It does not speak to the landing step.
- Scenario Entity Keys G2: applies to the GUID fix.
- Paused & Stepped §10 F1 / R-3038: satisfied, measured; not the cause.

### 17.y.1 CE-4794 ① ② — the build: ONE landing rule, `StepLanding` *(coordinator, `2026-12-03`; build-state: BUILT)*

**The rule (R-3035 extended past the kernel modules, R-4308 ④).** In Deterministic mode (`ParallelEntities.Mode`, R-4218) a result submitted
off the frame at frame `F` lands:
- on a **paused** frame, as soon as it is complete. No step runs on a paused frame. Probe ① measured none between two steps of a verify run, and the load (before step 1) needs this: R-243 / R-244 are unchanged;
- on the **first advancing frame after `F` at the latest**, waited for there if it is not ready.

In Throughput mode it lands as soon as it is complete, as before.

```mermaid
classDiagram
  class StepLanding {
    <<static, Fdp.Core.Jobs>>
    +FrameOf(EntityRepository?) long
    +MayLand(Task, long submittedFrame, EntityRepository?) bool
  }
  class SimulationModeSelector { <<existing R-4218>> }
  class GlobalTime { <<existing>> +FrameNumber +IsAdvancing }
  class StaticObstacleBakeSystem { <<existing>> -_runningFrame -SimOrWallSeconds() }
  class DeployProcessorSystem { <<existing>> -Validation.Frame }
  class TrainingFlow { <<existing>> -_callFrame }
  class ScenarioVerification { <<existing>> +checkIn do-row: settles the station's wait }
  StepLanding ..> SimulationModeSelector : reads the mode
  StepLanding ..> GlobalTime : reads the frame
  StaticObstacleBakeSystem ..> StepLanding : the bake commit
  DeployProcessorSystem ..> StepLanding : the check-in validation
  TrainingFlow ..> StepLanding : every service call
```
*What the picture shows that the prose hid:* one rule with three callers, and no caller keeps its own copy of it. The check-in long poll
is NOT a caller (see the sequence below).

| site | submit frame | change |
|---|---|---|
| obstacle bake (`StaticObstacleBake.cs:198`) | `_runningFrame` at `StartBake` | the commit lands through `MayLand`. ⭐ The **debounce and the latency cap count sim time** on an advancing frame in Deterministic mode, and wall time otherwise. When the clock domain flips, the timers restart. That flip happens at step 1 in a verify run, so the start step is a sim-time one too. ⛔ A pinned landing alone would still start the bake at a wall-chosen step |
| `DeployProcessorSystem.PollValidations` (`:542`) | `Validation.Frame` at `ValidateCheckInAsync` | `MayLand` replaces `IsCompleted` |
| `TrainingFlow.PollCall` (`:167`) | `_callFrame` at `Call` | `MayLand`. The preview and the spool flush are not sim state and are left as they are |
| ⚠ the check-in **long poll** (`TickIdle`, `:206`) | none: it is armed long before the check-in that completes it | ⛔ `MayLand` cannot pin it, because waiting at the next step would wait for a check-in that has not come. ⭐ Measured: the scenario `checkIn` do-row is already synchronous (`ScenarioVerification.cs:1914`, `GetResult()`), and the core sets the waiter's TCS before returning. The wall-chosen part is ONE hop, the `Task.Run` unwrap proxy in `EmbeddedTrainingService.WaitCheckInAsync` (the core TCS has `RunContinuationsAsynchronously`). ⇒ the do-row **settles the hop**: after the call it waits (bounded, 2 s) until every station flow that listens at that station holds a completed wait. The flow then lands it on its next tick, a fixed frame |

```mermaid
sequenceDiagram
  participant D as director (checkIn do-row, step S)
  participant C as TrainingService core
  participant P as pool (unwrap proxy)
  participant F as TrainingFlow (seat at that station)
  F->>C: WaitCheckInAsync (armed earlier, Task.Run)
  D->>C: CheckInAsync(...).GetResult()
  C-->>C: TrySetResult(waiter TCS)
  C-->>P: proxy continuation queued (async)
  D->>F: settle: SpinUntil(flow.WaitCompleted, 2 s)
  P-->>F: proxy completes
  Note over F: next Tick (fixed frame) — OnWait lands, CallFrame stamped
  F->>C: next calls — land via StepLanding at the next step
```
*What the picture shows that the prose hid:* the only wall-chosen edge is P → F, and the director already stands in the right place to
close it, because it made the check-in synchronously.

**Live play / Throughput:** unchanged (R-3035). A real trainee's check-in is outside input, like a key press. It lands when it comes.

**Rejected:**
- Calling the core's `WaitCheckIn` on the frame thread. `Sweep()` can write the store under the same lock (`TrainingService.cs:54-61`), which is a frame hitch (§12 A-2).
- Making the core's TCS continuations synchronous. The HTTP host's `await` would then write its reply on the thread that checked in.
- One `StepLanding` object per owner holding state. The submit frame is one `long` per site, and the rule needs no other state.

**Proof (R-4277):** `python3 scripts/stepped-hash.py --verify <s> --threads 1,1`, then `1,4,8`, STATE EQUAL on `ua-tank-ammo` (the bake),
`tr-episode-late-join` (the polls) and `mk-qualification` (CE-3516). A `StepLanding` rail: Deterministic, not ready ⇒ paused frame false,
next advancing frame waits and is true; Throughput ⇒ `IsCompleted`.

**⭐ AS-BUILT `2026-12-03` — PROVEN** (`9f1082c284` bake + rule, `1166b30337` deploy validation + training call + the settle hooks, `60a42f55ec` the
director's checkIn do-row settles the flow's long poll). `HROT_PARALLEL_SIM=1 stepped-hash.py --verify` at `1,1` and `1,4,8` ⇒ **STATE EQUAL on all six
runs** of `ua-tank-ammo`, `tr-episode-late-join`, `mk-qualification` (incl. the 1-vs-4 residual backend measured before the settle line). Rails
`StepLandingTests` 3/3. ⚠ The run's raw `hash` and its `tick` count still differ — the tick count is wall-paced frames (sim time is equal at runFor)
and the raw hash includes `EntityGuid` (random per run; ③, the frame-keyed GUIDs, was built earlier at `cf600bb02c`), which the compared state excludes. Built as designed — no deviation.


⚠⚠ **`2026-12-10` (backend, CE-3564) — the wait is ON THE FRAME, and nothing beats meanwhile.** 📐 The obstacle bake of a destroyed tank (`hill-attack`)
takes 5.1–6.3 s on the cloud VM; `MayLand`'s `task.Wait()` holds the frame that long ⇒ no heartbeat ⇒ the master ejects the node after 5 s
([Cluster Load Phase §12](../DESIGN_Cluster_Load_Phase.md) — CE-2417's pump beats only while a node LOADS). The landing step is still right (the verdict
is unchanged); the editor is left out of the in-sync set and refuses its next load ([Scenario Regression §7a](../DESIGN_Scenario_Regression.md)). Lean:
the CE-2417 pump also beats while a landing wait is in flight and its work reports progress.
⭐ **AS BUILT (`1cd7fa66f1`):** `MayLand` waits inside an active scope of `LoadProgress.Of(world)`; `StepLanding.Start(world, work)` runs the work with that
progress as its ambient one (the bake uses it and reports per stage). ⚠ The editor's master runs on the same frame, so it is fixed on the MASTER side too:
a gap > 1 s between its own ticks is not counted against its nodes (`ClusterMaster.ForgiveOwnStall`, [Cluster Load Phase §12](../DESIGN_Cluster_Load_Phase.md)).

## 18. ⭐⭐⭐ `CE-4087` — **A LATE SIMHOST AND A SWALLOWED PLAY: who is in the step set, and a time command is never silent** *(AS-BUILT `2026-10-28`, backend)*

📐 **The measured report (the `CE-4080` run, `2026-10-28`).** Orchestrator + CGF + SimHost started back to back and a live load posted at once: the
load's pause expected acks from `[400]` only (SimHost `1` had not registered), one resume was logged, then CGF and SimHost stayed
`isPaused:true totalTime:0` for minutes while the master ran; later `/sim/pause` and `/sim/play` on CGF logged NOTHING on the master;
`SwitchTimeModeWireDto` ran at ~2 samples/s per node (CGF sent 796, received 1431).

⛔ **What is NOT established — stated so nobody over-trusts the fix.** Re-run fourteen times on the unfixed build (same start order; SimHost frozen
at boot with `SIGSTOP` and thawed 0–5.5 s around the load; load at the instant CGF answers; with and without two Player processes; `startPaused`
true and false; play at once or after 6 s; a frozen SimHost across six mode switches) the clock **never stuck**: every run ran the clock
after play, the late SimHost joined the next pause's set (`[400, 1]`), and the wire counters stayed at `sentSamples: 0` / `receivedSamples: 3–9`
per node. ⇒ the stuck state's trigger was not reproduced and its root cause is **not proven**. What the code and the report do establish:

| fact | where | consequence |
|---|---|---|
| a resume to a master that was already running returned **silently** — no line, no sample | `MasterSyncController.SwitchToContinuous` (old guard) | ⭐ the reported symptom exactly: the master `Continuous`, nodes on a stale pause, and "play" answered by nothing. A node left behind could never be brought back by the operator |
| the step barrier admitted a node on its **advert**, not on being **in sync** | `ClusterMaster.StepRoster` (read no `_inSync`) | R-4014 / K6 says a node not in sync never participates; a SimHost still being caught up would have gated every step |
| `sentSamples` > 0 on a node that originates no mode switch is impossible while the echo guard holds | `SwitchTimeModeDescriptorTranslator.ScanAndPublish` (suppresses only the LAST ingested sample) | ⚠ the 796 means the guard was breached in that run; **how is open** — the case the guard misses is a `Take` returning several distinct samples, and the topic's history depth is 1, so that case is unproven (a frozen SimHost thawed after six mode switches echoed nothing) |
| only `MasterSyncController` publishes `SwitchTimeModeEvent` | grep over `Hrot/` + `FDP/` | the ~2/s traffic is **not expected** (steady state is a handful of samples per run); it is a symptom of the unexplained state, not a protocol rate |

**What was built (each with a rail, each red-proved):**

```mermaid
sequenceDiagram
  participant Op as Operator (CGF /sim/play)
  participant M as MasterSyncController
  participant N as a node on a stale pause
  Op->>M: ResumeTimeIntent
  alt master was paused (Stepping / BarrierPending)
    M->>N: SwitchTimeModeEvent(Continuous, anchor = now)   (as before)
  else master already running   ⛔ was: return, silently
    M->>M: log "[TimeSync] RESUME (already running)"
    M->>N: SwitchTimeModeEvent(Continuous, anchor = the tick _totalTime belongs to, snapshot = _totalTime)
    Note over N: re-anchors to the master — a no-op for a node already right, the cure for one that is not
  end
```
*What the picture shows that prose hid:* the already-running branch used to have no arrow at all.

| change | rail |
|---|---|
| ① `SwitchToContinuous` is idempotent in STATE and never swallowed on the wire: already running ⇒ the Continuous sample is announced again (snapshot = the master's own sim time, anchor = `_lastTickSample`) and the command is logged. Mode, sim time and rate are untouched. ⚠ TCU-MC001 §7 *"is a no-op when already Continuous"* is REWRITTEN to this | `MasterSyncControllerTests.MasterSyncController_SwitchToContinuous_WhenAlreadyContinuous_ReannouncesTheRunningStateAndChangesNothing` · `CE4087_A_ResumeTimeIntent_to_a_running_master_still_reaches_the_wire` |
| ② every time command leaves a `[TimeSync]` line on the master (snap, jump, scale join pause / resume / step, which already had one) | — (logging) |
| ③ `ClusterMaster.StepRoster()` requires **in sync**: a node registering while the cluster runs, or restarting mid-run, enters the step set — roster republished to the clock — when its catch-up completes, and a node whose catch-up fails never gates a step. Q91 §4-D′ amended | `ClusterMasterCatchUpTests.CE4087_A_node_joining_a_running_cluster_enters_the_step_set_when_it_is_in_sync_and_not_before` |
| ④ the set APPLIES when it arrives (already built, P3) is now pinned for the join direction | `MasterSyncControllerTests.CE4087_A_node_that_registers_after_the_pause_is_in_the_step_set_at_the_next_step` |
| ⑤ the load itself waits on the bootstrap latch, whose mandatory set now includes the roles `Brain` and `MuscleGround`, and is refused without them — the agreed fix for the way the report was reached | [`DESIGN_Cluster_Load_Phase.md`](../DESIGN_Cluster_Load_Phase.md) §9.2 |


## 19. ⭐⭐ `CE-4208` — **the time wire leaves the engine** *(DESIGN `2026-11-02`, backend; R-134)*

🔒 User, `2026-11-02`: *"whenever there is the same structure that serves as a network structure and internal structure, this is not
desired … even if we need to duplicate the structures."* 📐 Measured by the R-134 guard (`StrictNetworkSeparationTests.CE4208_*`):
the five time DDS types live in `Fdp.Toolkits/Time/Messages`, and their translators and `TimeNetworkModule` live in `Fdp.Toolkits` too.

```mermaid
classDiagram
    direction LR
    class SlaveSyncController { <<Fdp.Toolkits, engine>> publishes TimeSyncProbeEvent · reads TimeSyncOffsetCalculatedEvent }
    class TimeSyncProbeEvent { <<NEW, Fdp.Toolkits, engine>> int ClientNodeId · long ClientSendTicks }
    class TimeSyncOffsetCalculatedEvent { <<existing, engine>> Rtt · NewOffset }
    class SlaveTimeSyncTranslator { <<MOVES to Fdp.Network.Cyclone>> the ONE probe → wire conversion }
    class MasterTimeSyncTranslator { <<MOVES>> wire only }
    class TimeSyncRequest { <<DDS, MOVES>> namespace kept }
    class TimeSyncResponse { <<DDS, MOVES>> namespace kept }
    class FrameOrderDescriptor { <<DDS, MOVES>> }
    class FrameAckDescriptor { <<DDS, MOVES>> }
    class SwitchTimeModeWireDto { <<DDS, MOVES>> }
    class TimeNetworkModule { <<MOVES>> the translator factory }
    SlaveSyncController ..> TimeSyncProbeEvent : publishes
    SlaveTimeSyncTranslator ..> TimeSyncProbeEvent : reads
    SlaveTimeSyncTranslator ..> TimeSyncRequest : writes
    SlaveTimeSyncTranslator ..> TimeSyncResponse : reads
    SlaveTimeSyncTranslator ..> TimeSyncOffsetCalculatedEvent : publishes
    MasterTimeSyncTranslator ..> TimeSyncRequest : reads
    MasterTimeSyncTranslator ..> TimeSyncResponse : writes
    TimeNetworkModule ..> SlaveTimeSyncTranslator : creates
```

*What the picture shows that the prose hid:* the response side is ALREADY separated — the controller reads only
`TimeSyncOffsetCalculatedEvent`; the one DDS struct on the engine's bus is the REQUEST the controller publishes.

```mermaid
sequenceDiagram
    participant C as SlaveSyncController (engine)
    participant B as FdpEventBus
    participant S as SlaveTimeSyncTranslator (network)
    participant M as MasterTimeSyncTranslator (network, master node)
    C->>B: TimeSyncProbeEvent(nodeId, t1)
    S->>B: Read TimeSyncProbeEvent
    S->>M: DDS TimeSyncRequest(nodeId, t1)
    M->>S: DDS TimeSyncResponse(t1, t2, t3)
    S->>B: TimeSyncOffsetCalculatedEvent(rtt, offset) — t4 captured at the boundary
    C->>B: Read TimeSyncOffsetCalculatedEvent
```

```mermaid
graph TD
    Common["Hrot.Common<br/>SlaveTimeTranslatorRegistration"] --> Cyclone["Fdp.Network.Cyclone<br/>(already referenced)"]
    NED["Hrot.Network.NED<br/>NedMasterTimeTranslators"] --> Cyclone
    IG["Hrot.IG<br/>IgNodeBootstrapper"] --> Cyclone
    Cyclone --> Toolkits["Fdp.Toolkits<br/>Time: controllers, events, ITickSource"]
```

*The module view's point:* every caller of `TimeNetworkModule` already references `Fdp.Network.Cyclone`, and Cyclone references
`Fdp.Toolkits` — the move adds no reference and no cycle.

| decision | why |
|---|---|
| ⭐ MOVE `TimeMessages.cs`, `Translators/*`, `SwitchTimeModeDescriptorTranslator.cs`, `TimeNetworkModule.cs` → `Fdp.Network.Cyclone/Time/`, namespaces KEPT | the topic name derives from the type's full name (AQ107 A) — a namespace change is a wire change |
| ⭐ SPLIT `TimeSyncRequest`: the controller publishes `TimeSyncProbeEvent` (engine); the slave translator converts | the only DDS struct on the engine's bus (`SlaveSyncController.cs:221`) |
| ⭐ drop `RegisterEvent<TimeSyncRequest/Response>` (`HrotSharedComponentRegistry.cs:235-236`), register `TimeSyncProbeEvent` | the response never rides the bus in production; the registration was the leak |
| tests that publish `TimeSyncResponse` on a bus (`ClockSkewDriftTests`, `TimeMessagesTests`) | follow the type to `Fdp.Network.Cyclone.Tests` (or reach it by reference) |
| ⛔ rejected: a new `Fdp.Time.Network` assembly | one more project for five files; Cyclone is already the FDP DDS assembly every caller references |
| gates | `SimTimeSyncIntegrationTests`, `TimeControlIntegrationTests` (filtered, base `8769f1c4b`), `Fdp.Toolkits.Tests` Time, `Fdp.Network.Cyclone.Tests` |


**⭐ AS BUILT, part ③ (coordinator build worker, `2026-12-01`) — BUILT; ① and ② untouched (they wait for the user).**
- `MacroInsertion.Request` (`MacroInsertion.cs:31`) and `AmbienceVerbs.Request` (`AmbienceVerbs.cs:163`) key the derived GUID on `PerceptionClock.Now(world)` = `GlobalTime.FrameNumber` (the existing "sim step" accessor, CE-3292; the verbs' neighbours already use it), not `SimulationTick`. `MacroExpansionSystem` (`:142`, `:202`): the child-wait timeout `ChildWaitLimitTicks` (3000) now counts sim STEPS, by the same accessor (it counted kernel frames, paused ones included; the constant keeps its name; `PublishedAtTick` now stores a step).
- ⚠ `self.Index` is the inserter's ENTITY SLOT, not a stable identity in principle (a recycled slot differs); it is the same across two loads of one scenario because the load order is, and `inserter`'s own GUID is also in the key. Not redesigned.
- **Other `SimulationTick` uses** (grep + graph; coverage not checkable): `ScenarioLoadStep.cs:320/364` (load readiness waits kernel frames BY DESIGN: it needs paused frames); `NetworkEntityMap` / `DisposalMonitoringSystem` / `LightweightRoundIdentitySystem` (graveyard stamps, frames by design); `HostedSubtree.cs:350`, `HsmRunner.cs:172/271`, `BTreeRunner.cs:87/120` (`_frameCount` for `IAIContext.FrameCount`; no consumer found; `HsmRunner :172` is a trace stamp); `PublishProbe` and the breakpoint manager (diagnostics). None is an identity or a brain timeout; none changed.
- **Rails:** `MacroExpanderTests.CE4794_AnInsertedMacrosGuid_IsTheSame_WhateverTheNumberOfPausedFramesBeforeStep1`, `ScenarioRulesTests.SetAmbience_TheLayersGuid_IsTheSame_WhateverTheNumberOfPausedFramesBeforeStep1`; both red with the key back on `SimulationTick`.
- **Measured:** `stepped-hash.py --verify test-macro-insert --threads 1,1` EQUAL, and `1,4,8` EQUAL (sim 10.000001 s, 45 entities). Goldens: no golden file changed (none was re-captured); the runs' goldens of `test-macro-insert`, `test-macro-two-teams`, `test-director-early/late` read "different" (positions off by up to ~4 m, `NavigationStatus.Phase` Following/Idle, one shot; the same four are already listed as differing at base in CE-4782 (b)); `ambience-air-raid` golden "same".
### ⭐ 19.1 AS-BUILT `2026-11-02` — deviations from the picture above

| deviation | why |
|---|---|
| `TimeMessages.cs` was SPLIT, not moved whole: `SwitchTimeModeEvent` and `TimeSyncOffsetCalculatedEvent` are engine bus events and stay in `Fdp.Toolkits/Time/Messages/TimeBusEvents.cs` (namespace kept) beside the new `TimeSyncProbeEvent` | only the five DDS types left (`Fdp.Network.Cyclone/Time/Messages/TimeMessages.cs`) |
| `TimeSyncProbeEvent.ClientNodeId` is a `Fdp.Core.NodeId`, not `int` | `S0IdTypesRailTests.S0_EveryNodeIdMember_IsANodeId` forbids a bare int node id; the translator converts to the wire `int` |
| `HighResUtcClock` became `public` | the moved translators (another assembly) stamp t1/t4 with it; one clock, no copy |
| tests: translator / wire tests (43) moved to `Fdp.Network.Cyclone.Tests/Time`; controller tests read `TimeSyncProbeEvent`; `ClockSkewDriftTests` feeds `TimeSyncOffsetCalculatedEvent` (the controller never read the wire response) | the claims stay; `TheHaltCannotStopTheClockTests` path list follows the files |

## 20. ⭐⭐ `CE-4316` — **Run to …'s TURBO: the ONE documented exception to the shared clock** *(AS-BUILT `2026-11-07`, backend)*

🔒 User, `2026-11-07`: *"the editor node special time controller would be a documented exception to otherwise unified and shared code. and may
be used only for these automatic fast skipping of the beginning of the scenario"* · *"CGF and SimHost running separately over the network…
only that C-mode deterministic 10 times speed fast stepping mode"* · *"be able to set the frame size, the time quantum, not to be limited to
1/60th … 1/30th or 1/20th … the speed up will be tremendous"*. 📄 The feature: [`DESIGN_Scenario_Lifecycle_Review.md`](../UX/DESIGN_Scenario_Lifecycle_Review.md) §2.8 (LC-10).

```mermaid
classDiagram
    direction LR
    class RunToController { <<Hrot.Presentation, NEW CE-4316>> Start(at, until, stepSeconds) · Tick() once per rendered frame · IsTurbo · Step }
    class ITimeTransportFacade { <<existing>> IsPaused · TotalTime · StepBy(s) }
    class MasterSyncController { <<existing, §17>> Step(s) · IsAwaitingStepAcks }
    class EditorSubsystem { <<existing>> TickNodeFrame(dt) the ONE node frame · TurboStep(s, step) the exception }
    class FramePacing { <<NEW>> lifts the window's frame cap while a run goes }
    RunToController --> ITimeTransportFacade : networked, StepBy one per frame
    RunToController --> EditorSubsystem : turbo delegate (only with OfflineNetworkFactory)
    EditorSubsystem --> MasterSyncController : Step(s) at once
    RunToController --> FramePacing
```
*What the picture shows that prose hid: the turbo is a DELEGATE the host hands in, not a second controller — a host without it (any networked
cluster) cannot take the exception, by construction. And the turbo runs the SAME `TickNodeFrame` as `Update`, never a copy of the frame.*

```mermaid
sequenceDiagram
    participant F as rendered frame (Update)
    participant R as RunToController.Tick
    participant E as EditorSubsystem.TurboStep
    participant M as MasterSyncController
    F->>R: Tick()
    loop until reached or 25 ms of wall spent
        alt last step landed (paused, no ACKs, clock moved)
            R->>R: stop? (time within half a step, or the condition on the world)
            R->>E: TurboStep(step, true)
            E->>M: Step(step), the clock moves now
            E->>E: TickNodeFrame(step): slave, kernel, timeline, bus, orchestrator
        else in flight
            R->>E: TurboStep(step, false), the frame only, so the ACK lands
        end
    end
    F->>F: the normal frame, the map drawn ONCE
```
*What it shows: why turbo is fast — the networked run pays ~4 rendered frames per step (the intent, the master reading it, the ACK, seen
landed: 0.3× measured, lifecycle §2.8), the turbo pays ~2 cheap node frames and draws once per 25 ms.*

| ⭐ the rule | |
|---|---|
| ⭐⭐⭐ **the exception is the turbo DELEGATE only** — `EditorSubsystem` passes it iff `_networkFactory is OfflineNetworkFactory` | ⛔ a networked host never gets it ⇒ CGF / SimHost over DDS keep the shared ACK-gated step |
| ⭐⭐ **still deterministic** — every step is the run's fixed quantum; a step is never asked while the last is in flight | ✅ rail: `RunToControllerTests.CE4316_Turbo_*` (2 s at 1/60 = 120 steps, never two in flight) |
| ⭐⭐ **the quantum is a setting of each run**, in (0, 1/6] s — default 1/60 on turbo (the live cadence), 1/6 networked (the 10× fast-forward quantum, option C) | ⚠ a bigger step is a little less like the live 1/60 run (movers and rounds are tuned near 1/60) — the user's call, per run |
| ⭐ **used ONLY by Run to …** | ⛔ not a play mode, not the ▶ path, not the film director (D-1 paces fixed steps against the wall) |

📐 **MEASURED `2026-11-07`** (`PreviewLifecycleRails.Run_to_stops_the_preview_at_the_time_paused`, headless cloud editor, `hill-attack`): **+5 s at
1/60 → 5.49 s wall = 0.9×** (was 0.3× networked-style); **+5 s at 1/20 → 2.68 s wall = 1.9×**. ⚠ Smaller than hoped: a step now costs ≈ 18 ms
— about **two node frames** (the step's own, plus one more for its ACK to be read) of ≈ 9 ms each, which is the scenario's kernel tick itself.
⇒ the remaining levers, ⛔ not built: ① let the ACK land in the step's own frame (halves the cost), ② a bigger step (linear, measured).

### 20.1 ⛔ `CE-6644` — a frame BETWEEN steps is not a pause *(ui, `2026-12-26`; build-state: BUILT)*

📐 **Measured (tutorial T32, Preview *Run to …* at 1/60):** the turbo's in-flight frames (`TurboStep(step, false)` above — the frame that only lets the step
land) came every ~6–10 steps, i.e. every 0.1–0.17 s of sim time. `StaticObstacleBakeSystem.Now` (§17.y.1) took each one for a PAUSE and flipped its debounce to
the wall clock and back, restarting the 0.5 s quiet period every time — so a laid deck stayed `Constructing` until the run stopped, the bridge layer never saw
it, its task never finished, and a unit chained on it (*when Layer A finishes task 1*) never moved. At 1/6 the steps between two in-flight frames covered more
than 0.5 s, and the headless verify run has no in-flight frames — which is why the same scenario passed there.

| decision | ⭐ as built | rejected (one line each) |
|---|---|---|
| what a non-advancing frame is | ⭐ in Deterministic mode, a frame within `StepGapWallSeconds` (0.25 s wall) of the last step is BETWEEN steps: the debounce keeps the sim clock; a longer stop is a pause (the wall clock, R-244) | make the turbo land every step in its own frame — the networked ACK-gated run has the same in-flight frames · count the quiet period in wall time while stepping — the bake would start at a wall-chosen step (§17.y) |

Rail: `StaticObstacleBakeTests.CE6644_AStepThatWaitsAFrameToLand_DoesNotRestartTheQuietPeriod` (1/60 and 1/6, an in-flight frame every 2 or 6 steps; red at 1/60
before the fix, green at 1/6 — the field's split exactly). Live: the T32 chain at 1/60 in a Preview run-to now fires (318 s), also under `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1`.

## 21. ⭐⭐ `CE-11019` + `CE-11022` — **a rate change re-anchors the slaves; the docs describe the anchor model** *(AS-BUILT `2026-11-21`, backend)*

🔒 Handoff: [`HANDOFF_Ui_To_Backend_Linked_Client.md`](batches/HANDOFF_Ui_To_Backend_Linked_Client.md) task 2 — the linked client's film rate
depends on every node agreeing on the rate.

```mermaid
sequenceDiagram
  participant Op as SetTimeScaleIntent (operator, replay clock, review)
  participant M as MasterSyncController
  participant S as SlaveSyncController
  Op->>M: SetTimeScale(r)
  alt running (Continuous, no pending barrier) and r changed
    M->>S: SwitchTimeModeEvent(Continuous, anchor = _lastTickSample, snapshot = _totalTime, TimeScale = r)
    Note over S: re-baselines and extrapolates at r — ⛔ was: no sample, the slave kept the old rate
  else paused / mid-barrier / same rate
    Note over M: no sample — the next resume carries the rate
  end
```
*What the picture shows that prose hid:* a slave has **no pulse** — its only input is the anchor. Before CE-11019 the rate branch had no arrow,
so the master ran at the new rate while every slave extrapolated the old one.

| fact | where |
|---|---|
| the slaves extrapolate `snapshot + (SyncedWallTicks − anchor) / Freq × TimeScale`; no `TimePulseDescriptor`, no PLL, anywhere | `SlaveSyncController.cs` class doc ("No TimePulse or PLL is used"); grep 2026-11-21: `TimePulseDescriptor`, `JitterFilter`, `MasterTimeController`, `SlaveTimeController` have no type left |
| the anchor is exact: `_totalTime` was last computed at `_lastTickSample`, and the master's next `Update` applies the new rate from that same tick | `MasterSyncController.Update` (the drain runs before the tick sample advances) |
| six `TimeConfig` fields have **0 production readers**: `PLLGain`, `MaxSlew`, `SnapThresholdMs`, `JitterWindowSize`, `AverageLatencyTicks`, `LockstepTimeoutMs` | named in `FDP.Toolkit.Time.md` (top section). ⚠ Kept, not deleted: they are public config surface — a removal is its own decision |

| rail | |
|---|---|
| `MasterSyncControllerTests.CE11019_A_rate_change_while_running_reanchors_the_slaves_and_only_then` | one sample carrying the rate at the master's own sim time and tick; none for the same rate or while paused |
| `SimTimeSyncIntegrationTests.CE11019_ARateChangeWhileRunning_KeepsAllNodesInSync` (TC-SYNC-7, row-8 suite) | the cluster stays within `MaxDriftSec` one second after a ×0.25 rate change |

⭐ The docs that described the PLL were folded: `FDP/Docs/projects/toolkits/FDP.Toolkit.Time.md` (an AS-BUILT top section, the rest marked
HISTORY), `.dev/_DONE/time-ctrl-unif/docs/DESIGN.md` §4.6 (SUPERSEDED note), and the stale `TimePulseDescriptor` line in the
`MasterSyncController.Update` comment.

## 22. ⭐ `CE-11057` — **the resume frame is ~3 µs long; the clock is UNCHANGED, motion survives it** *(`2026-11-25`, backend)*

```mermaid
sequenceDiagram
  participant H as host (▶ / POST /sim/play)
  participant M as MasterSyncController.Update
  participant S as SlaveSyncController.Update
  participant W as systems (motion, brains)
  H->>M: ResumeTimeIntent
  M->>M: SwitchToContinuous: anchor = now (tick T)
  M->>S: SwitchTimeModeEvent { BarrierWallTicks = T }
  M->>M: same Update samples again: dt = now′ − T (~3 µs)
  M-->>W: the resume frame: dt ≈ 3 µs
  S->>S: first Update after the event: dt = SyncedNow − T (real time, tiny if it ticks just after T)
```

*What the picture shows that prose hid: the master's resume frame is the gap between two clock reads in ONE Update — a frame with no meaning —
and a slave's first frame is real elapsed time from the same tick, which can also be tiny by chance.*

| | as is (measured) | status |
|---|---|---|
| ⚠ **master** | the `Update` that drains a resume samples the clock twice (`SwitchToContinuous` anchors, then `Update` samples) ⇒ a ~**3.3 µs** frame (📐 live `fl-napalm-strike`, the editor's single node) | ⏸ **unchanged** — a fix (that frame advances nothing) was built, then REVERTED on the user's call: [`CE-4689`](Blueprint_Issues_Tracker.md) holds the findings and the open questions |
| ⚠ **slave** | its first frame after the event is `SyncedNow − T` — honest elapsed time, usually ms, tiny if the slave ticks just after the master resumed | ⏸ **unchanged** — the same rule was built and dropped uncommitted: [`CE-4690`](Blueprint_Issues_Tracker.md). Rail `SlaveSyncControllerTests.CE11057_ASlavesFirstFrameAfterAResume_IsTheRealTimeSinceTheMastersResumeTick` pins today's behaviour |
| ✅ **consumers survive a too-short frame** | `Fdp.Toolkit.Motion.StepVelocity.Of` — a motion model that writes velocity = step ÷ dt KEEPS its velocity on a frame under 0.1 ms (`FixedWingModel.Pose`, `DescentModels`). ⛔ before: ÷ max(dt, 1e-4) wrote 150 m/s × 3 µs ÷ 0.1 ms = **4.9 m/s**, the route read the A-10 as "already flying", clamped it to its 60 m/s stall, and it re-accelerated for ~20 s | ✅ BUILT — this alone fixes the plane, whatever the clock does (rail `FixedWingModelTests.CE11057_*`: 64.9 m/s without it, 150 with it) |

⭐ **User, `2026-11-25`:** *"It is a pretty sensitive change that needs deeper thinking if it cannot break something. What about the stepped
deterministic timing? … the replay, recording, all those timings? … the future barrier? … Let's be extremely cautious here."* ⇒ the clock
stays as it was; `CE-4689` / `CE-4690` carry what was measured and what was not.

## ⭐ WHERE THE TASKS WENT

⛔ **This document is the ARCHITECTURE and the EVIDENCE. It carries no task list** — ⭐ that is
📄 **[`PLAN_Time_System_Refactor.md`](PLAN_Time_System_Refactor.md)**, and keeping them apart is
deliberate: ⚠ **the architecture changes when a measurement changes; the order changes when a priority
changes.**

| old id *(pre-merge)* | now |
|---|---|
| `TC-1` … `TC-8` *(time subsystem)* | **`T1` … `T7`** |
| `RF-0` … `RF-11` *(write path)* | **`W0` … `W5`** *(`RF-0` is DONE — the `isFrozen` arm)* |
| ⭐⭐⭐ **and before any of them** | **`T0` — make the integration net work** |
