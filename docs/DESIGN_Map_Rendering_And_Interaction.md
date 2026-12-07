<!--STATUS
state: LIVE
build-state: REFERENCE (describes the AS-IS; the TO-BE is owned by UXI-23 and UXI-07)
updated: 2026-09-19
verified: 2026-09-19 — the AS-IS was measured 2026-08-28; sections 3.2 and 4.2 were RE-measured 2026-09-19
  (graph + grep, coverage checked) and corrected in place. Every other numeric claim carries its own date.
current-answer: read section 1 (the two halves) first — it is the orientation. Section 2 is the
  AS-IS with diagrams, section 3 the interaction path, section 4 the TO-BE including the restored
  tool stack, section 5 the risk register that governs any merge.
rulings: R-137 unification may not cost a feature; if it does, put it back as configuration.
  gizmo != tool (user, Q27, 2026-08-10) — the taxonomy is encoded in the interfaces.
  The pack owns construction, the host decides scheduling (user, 2026-08-28).
known-conflict: docs/designs/gizmos-1/gizmo-input-focus-design.md section 14 says the FRONTEND keeps a
  tool stack; UX_Feature_Tool_Model.md (UXI-07, newer and user-ruled) puts the MODAL stack in the
  BACKEND. RECONCILED in section 1.3: the word names two different mechanisms at two layers.
known-rot: ✅ NONE OPEN. The two items found 2026-09-10 (SNAPSHOT_Map_Interaction_Architecture.md §6)
  were REPAIRED 2026-09-19, in place, each with a correction banner naming what the old text said:
  (a) §3.2's sequence diagram now shows the drain as the EVENT ADAPTER it became at UXI-07 step 3b, with
  the tool bodies in ScenarioToolRegistrations; (b) §4.2's table no longer marks IToolController /
  ActiveModal / ModalStack / PushModal / Cancel "NOT-BUILT" — all are BUILT (UXI-07, 2026-09-09), and the
  section's "suspend != deactivate" warning is marked resolved with the mechanism that resolved it.
  ⚠ One NEW caveat recorded in §4.2 rather than as rot: ShowOnToolbar is set on 6 descriptors and read by
  0 consumers (UXI-07 steps 5-6, open, CE-259m). Otherwise every numeric claim carries its measurement date.
see-also: docs/SNAPSHOT_Map_Interaction_Architecture.md — a 2026-09-10 SNAPSHOT of composition,
  ownership and data flow as built, plus a findings ledger and the user rulings of that date. It owns
  nothing and does not redraw this file's diagrams; it records what this file's layer view does not:
  who BUILDS what per host, and the four-store selection reality.
related-designs:
  - docs/DESIGN_Map2D_Relief_Background.md — the 2-D map's relief background: new layers in the render frame's order (RB-9)
  - UX/DESIGN_Map_Interaction.md — E8: the TO-BE of drawing, picking and placing on the map (one drawing core, visible tool and pick)
  - DESIGN_Map_North_Up.md — CE-1040: the 2-D camera draws world Y UP (north-up); the gizmo terminal's input goes through the camera.
  - DESIGN_Visual_Effects.md — two more map layers (2-D and 3-D effects) attached by MapInteractionPack.AttachMapLayers; replaces EffectPresentationGizmo.
  - docs/DESIGN_Map_3D_Mode.md — a 2-D/3-D switch on this canvas: a MapCamera3D subclass, IMapLayer.Draw3D
    (default no-op), MapCanvas.Draw branching on the camera, deltaWorld taken from the camera. The input chain is unchanged.
  - docs/UX/UX_Feature_Selection.md — owns UXI-11: what a pick BECOMES once this file's chain has
    produced one (the store, the request, the notification, the egress). This file stops at the pick.
-->
# Map rendering & interaction — how it works, and where it is going

> **Scope.** The 2-D map: what draws it, what makes it interactive, and how the pieces divide across
> the frontend/backend boundary. **Owns nothing** — it is the shared reference that
> [`UXI-23`](UX/UX_Feature_Map_Parity.md) *(map unification)* and
> [`UXI-07`](UX/UX_Feature_Tool_Model.md) *(the tool model)* both build against.
>
> 📐 Written because two slices in a row hit architecture nobody had written down.

---

## 1. The two halves

### 1.1 One sentence

🔒 **The map looks different per host because each host's BACKEND emits a different set of primitives —
not because anything draws differently.** There is exactly **one** terminal, shared by all five hosts.

### 1.2 The layer map

```mermaid
graph TD
    HW["Raylib hardware input"]
    T["TERMINAL<br/>GizmoMap.Presentation.DebugGizmoLayer<br/>454 lines"]
    A["ADAPTER<br/>Fdp.Presentation.Vis2D.Layers.DebugGizmoLayer<br/>256 lines - zero HW input calls"]
    W["WIRE<br/>DebugPrimitive 64B - GizmoTypeId<br/>DDS GizmoInteractionBatch"]
    B["BACKEND per host - ECS<br/>buffer + 3 systems + gate"]
    H["Five hosts<br/>IG - SimHost - CGF - Editor - ReplayBrowser"]

    HW --> T
    T --> A
    A --> W
    W --> B
    H -->|"all five construct the ADAPTER"| A
    B -->|"emits primitives"| W
    W -->|"frame of primitives"| T

    classDef shared fill:#d5efd5,stroke:#2a7
    classDef perhost fill:#ffe0e0,stroke:#a33
    class T,A,W shared
    class B perhost
```

| layer | shared today? | evidence |
|---|:--:|---|
| **terminal** — hit-test, input capture, drawing | ✅ **one** | one inner layer; `GizmoMap.Presentation/Layers/DebugGizmoLayer.cs` |
| **adapter** — the FDP face of it | ✅ **one** | `Fdp.Presentation/Vis2D/Layers/DebugGizmoLayer.cs`; all five hosts import `Fdp.Toolkit.Vis2D.Layers` |
| **wire** — the primitive language | ✅ **one contract** | `GizmoMap.Contracts/Primitives/DebugPrimitive.cs` |
| 🔴 **backend** — what to draw, and the tools | ⛔ **diverges per host** | this is `UXI-23`'s whole subject |

⚠ **The adapter is genuinely inert on input:** 📐 measured — **zero** `Raylib.IsMouse*`/`IsKey*` calls;
`HandleInput`/`HandleKeyInput` return `false` and `PickEntity` returns `null` (`:111`, `:114`, `:116`).
It delegates to the inner terminal (`:83`) and translates `Commit`/`Cancel` into `FdpEventBus` events.

### 1.3 "Dumb terminal" — 90% true, and the word *stack* means two things

| claim | verdict |
|---|---|
| the terminal decides what a press **means** | ✅ **no** — the backend does. `InputCaptureBinding` is emitted by `GlobalGizmoManager:138` and `DataDrivenGizmoSystem:334,373`, consumed by the terminal at `:124`, railed by `DebugGizmoLayerCaptureTests` |
| the terminal decides **which physical button** starts one | ⚠ **yes** — it still names `MouseButton.Left` and `KeyboardKey.Escape` |
| the terminal holds tool **state** | ⚠ **one slot** — `_activeTool` (a `GizmoInteractionProxyTool`), not a stack |

⇒ 🔒 **The residual smartness is input VOCABULARY, not semantics.**

**The two stacks — this is the reconciliation:**

| | **frontend stack** *(routing)* | **backend stack** *(modality)* |
|---|---|---|
| holds | which input handler receives mouse/keys | which editing **operation** is active vs suspended |
| doc | `gizmo-input-focus-design.md` §14 — *"for routing … no semantic decisions in the stack"* | `UXI-07` — `IToolController`, `ModalStack`, `PushModal` |
| today | ⚠ collapsed to a single `_activeTool` slot | ✅ **BUILT** *(`UXI-07`, `2026-09-09`)* — ⚠ **corrected `2026-09-19`; this cell used to read "🔴 does not exist"** |

⭐⭐ **And the FOCUS slot behind the frontend column is now ONE, shared** — `GizmoFocusRegistry`, a single
instance handed to **both** arbiters by `MapInteractionPack`. ⛔ Before that, `GlobalGizmoManager` and
`DataDrivenGizmoSystem` each held a private `_focusedGizmo` and *"at most one exclusive focus per
subsystem"* was true only by `ToolController` convention. 🔒 `R-144` · 📄 `Architect_Question_68` §6.

---

## 1.4 INVENTORY — the gizmo seam, enumerated

⚠ **Recorded because §4 names WHERE things should live**, and a design may not claim a set it did not
enumerate. ⭐ The MCP graph was disconnected; run through the **CLI fallback** *(`CLAUDE.md`: the same
binary serves every tool)*:

```bash
codebase-memory-mcp cli search_graph \
  '{"project":"home-user-HROT","name_pattern":".*Gizmo.*","label":"Interface"}'
# total: 16   has_more: false
```

| interface | role |
|---|---|
| `IStatelessGizmo` | ⭐ **the map projectors** — `UXI-23` |
| `IGlobalStatelessGizmo` | screen-space stateless draw |
| `IEntityStatefulGizmo` · `IStatefulGizmo` | ⭐ **the tools** — `UXI-07` |
| `IGizmoDefinition` | ⭐ registration record: `RequiredComponents`, `VisibilityPolicy`, `GizmoTypeId` |
| `IGizmoVisibilityPolicy` | ⭐⭐ **the per-rule visibility seam** — only `AlwaysVisiblePolicy` / `NeverVisiblePolicy` exist |
| `IGizmoInteractionHandler` | where `RequiresExclusiveFocus` is declared |
| `IGizmoControllable` | the host's handle onto its `GizmoExecutionController` |
| `IGizmoDrawBuilder` · `IGizmoSource` · `IGizmoTransport` · `IGizmoUiStatePublisher` | the draw/feed/wire surfaces |
| `IGizmoNetworkFactory` · `IBehaviorGizmoFactory` · `IGizmoUndoRecord` | construction + undo |

⚠ **Three were absent from my prose before this enumeration** — `IGlobalStatelessGizmo`,
`IGizmoUndoRecord`, `IGizmoUiStatePublisher`. 📌 Exactly why the rule exists.
🔒 **`IGizmoUndoRecord` is a live question for `UXI-07`**: a suspend/resume stack and an undo record are
adjacent concerns, ⛔ and this document does **not** claim to have analysed their interaction.

## 2. Rendering — the AS-IS

### 2.1 Two gizmo kinds, one buffer

```mermaid
classDiagram
    class DebugPrimitiveBuffer {
        <<one per host>>
        +DrawSemanticShape()
        +EmitRaw()
        +EndFrame(dt)
    }
    class TogglablePostSimulationGroup {
        +bool Enabled
    }
    class GizmoExecutionController {
        -int _listenerCount
        +AddListener()
        +RemoveListener()
    }
    class StatelessGizmoSystem {
        <<projectors - THE MAP>>
    }
    class DataDrivenGizmoSystem {
        <<entity gizmos - HANDLES>>
        -Func isSelectedPredicate
        +CancelInteractiveTools()
    }
    class GlobalGizmoManager {
        <<screen-space tools>>
        -IEntityStatefulGizmo _focusedGizmo
        +Register(id, gizmo)
        +CancelInteractiveTools()
    }
    class IStatelessGizmo {
        <<interface>>
        +Draw(view, entity, builder)
    }
    class IGizmoDefinition {
        <<interface>>
        +Type[] RequiredComponents
        +IGizmoVisibilityPolicy VisibilityPolicy
        +uint GizmoTypeId
        +CreateInstance(view, entity)
    }
    class IGizmoVisibilityPolicy {
        <<interface>>
        +IsGloballyEnabled(view)
        +IsEntityVisible(view, entity)
    }

    GizmoExecutionController --> TogglablePostSimulationGroup : gates
    TogglablePostSimulationGroup *-- StatelessGizmoSystem
    TogglablePostSimulationGroup *-- DataDrivenGizmoSystem
    TogglablePostSimulationGroup *-- GlobalGizmoManager
    StatelessGizmoSystem ..> IStatelessGizmo : runs
    DataDrivenGizmoSystem ..> IGizmoDefinition : instantiates
    IGizmoDefinition --> IGizmoVisibilityPolicy
    StatelessGizmoSystem --> DebugPrimitiveBuffer : writes
    DataDrivenGizmoSystem --> DebugPrimitiveBuffer : writes
    GlobalGizmoManager --> DebugPrimitiveBuffer : writes
```

🔒 **All three write into ONE buffer, inside ONE group, behind ONE gate.** ⇒ ⚠ **map rendering and editing
handles are not separable** — anything done to the group touches both.

### 2.2 The taxonomy — `gizmo ≠ tool` *(user ruling, Q27, `2026-08-10`)*

| category | encoding | examples | how many active | owner |
|---|---|---|---|---|
| **not a tool** — status draw | `IStatelessGizmo` | symbols, health bars, route lines | many, per entity | **`UXI-23`** |
| **modeless tool** | `IEntityStatefulGizmo`, `RequiresExclusiveFocus => false` | `LayerControlGizmo`, `EntityDragGizmo` | several at once | `UXI-07` |
| **modal tool** | `IEntityStatefulGizmo`, `RequiresExclusiveFocus => true` | `EntityRotatorGizmo`, `MeasureGizmo`, pickers | 🔒 **at most one per subsystem** | `UXI-07` |

⚠ `UXI-07`: *"The taxonomy exists; the enforcement does not"* — each engine consults the flag only within
itself *(its two-arbiter defect)*.

### 2.3 The render frame

```mermaid
sequenceDiagram
    participant K as Kernel PostSimulation
    participant G as TogglablePostSimulationGroup
    participant S as StatelessGizmoSystem
    participant D as DataDrivenGizmoSystem
    participant M as GlobalGizmoManager
    participant Buf as DebugPrimitiveBuffer
    participant Term as Terminal

    K->>G: Execute(dt)
    alt gate disabled
        G-->>K: skip - nothing drawn
    else enabled
        G->>S: project each matching entity
        S->>Buf: SpatialAnchor, Box2D pick, SemanticShape
        G->>D: update entity gizmos
        D->>Buf: handles - plus InputCaptureBinding for the focus holder
        G->>M: update screen-space tools
        M->>Buf: measure line, menus, layer control
    end
    K->>Buf: EndFrame(dt)
    Buf-->>Term: one frame of primitives
    Term->>Term: draw - no semantic decisions
```

---

## 3. Interaction — the AS-IS

### 3.1 Press to commit

```mermaid
sequenceDiagram
    actor U as User
    participant Term as Terminal
    participant Proxy as GizmoInteractionProxyTool
    participant Ad as Adapter
    participant Bus as FdpEventBus / DDS
    participant Giz as Backend gizmo

    U->>Term: left press
    Term->>Term: hit-test primitives
    Note over Term: pick yields GizmoPickToken<br/>entity + GizmoTypeId
    Term->>Proxy: create - arm on press
    U->>Term: drag
    Term->>Proxy: HandleDrag
    Proxy->>Ad: interaction event
    Ad->>Bus: GizmoInteractionDragEvent
    Bus->>Giz: routed by entity + GizmoTypeId
    Giz->>Giz: mutate state - redraw next frame
    U->>Term: release
    Proxy->>Ad: Commit
    Ad->>Bus: GizmoInteractionCommitEvent
    Bus->>Giz: apply
    Proxy-->>Term: onExit - clears _activeTool
```

🔴 **`GizmoTypeId` is a WIRE CONTRACT.** It is the FNV-1a hash of the implementing type's **full name**
(`DebugPrimitive.cs:140`, `[FieldOffset(60)]`), sent as `GizmoInteractionBatch.PickGizmoTypeId` and echoed
back by the terminal. ⇒ ⚠ **renaming or merging a gizmo class silently breaks remote dragging while the
handle still draws** — and a single-process test cannot see it, because both sides hash the same name.

### 3.2 Tool activation

> ⭐⭐ **CORRECTED `2026-09-19`.** The diagram below used to show `ToolActivationDrainSystem` owning
> `ToggleEntityGizmo` and constructing each tool's gizmo. ⛔ **That has been false since `UXI-07` step 3b**
> *(`2026-09-09`)*: the drain is **an EVENT ADAPTER and nothing else** — it turns a target-less
> `ActivateEditorToolEvent` into `IToolController.Activate(id, target)` by supplying the primary selection,
> and **the tool bodies live in `ScenarioToolRegistrations`**. 📄 The rot was recorded in
> [`SNAPSHOT_Map_Interaction_Architecture.md`](SNAPSHOT_Map_Interaction_Architecture.md) §6 and is repaired here.

```mermaid
sequenceDiagram
    participant UI as Toolbar / context menu
    participant Bus as World bus
    participant Drain as ToolActivationDrainSystem
    participant TC as ToolController
    participant Reg as ScenarioToolRegistrations
    participant D as DataDrivenGizmoSystem
    participant M as GlobalGizmoManager

    UI->>Bus: ActivateEditorToolEvent(Tool)
    Bus->>Drain: drained each frame
    Drain->>Drain: target = PrimarySelected
    Drain->>TC: Activate(ScenarioToolIds.ForEditorTool, target)
    TC->>TC: CancelOtherArbiter, then the registered activation
    TC->>Reg: run the tool's activation body
    alt Edit or Route
        Reg->>D: ActivateGizmo VertexEdit / RouteWaypoint
    else Measure
        Reg->>M: Register MeasureGizmo
    else Rotate
        Reg->>D: ActivateGizmo EntityRotator
    else collaborator missing
        Reg-->>UI: Unserviceable - tool name + reason
    end
```

⭐⭐ **The *declare-and-report-unserviceable* pattern survives the move** — per tool, with name and reason,
defaulting to the FDP log and rail-injectable. ⚠ **But the REPORTER moved with the bodies:** it is
`ScenarioToolRegistrations` / `ToolReport` that reports now, not the drain *(the drain keeps only its own
refusals — "no arbiter wired")*. 🔒 **It is still the pattern the map should copy, not redesign.**
⚠ Where an operator actually SEES that report is measured in
[`UX/UX_Feature_Tool_Model.md`](UX/UX_Feature_Tool_Model.md) §4.7e — the Message Log window, not a toast.

### 3.3 Why a handle may or may not appear — **three gates, all silent**

| # | gate | where |
|---|---|---|
| ① | the host composed the collaborator | the drain's `Func<>` resolvers — ⭐ **reports** when null |
| ② | the selected entity carries the tool's component | `ToggleEntityGizmo<T>` — ⇒ **per ENTITY, not per host** |
| ③ | the entity is drawn at all | `isSelectedPredicate` — `null` on IG/CGF *(always draw)*, selection-gated elsewhere. ⚠ `DataDrivenGizmoSystem:308` — **`null` means ALWAYS, not never** |

### 3.4 Focus — single slot, first-come, silent denial

```csharp
// GlobalGizmoManager.Register, :66
_activeGizmos[id] = gizmo;
if ((gizmo.RequiresExclusiveFocus || gizmo.WantsRawInput) && _focusedGizmo == null)
{ _focusedGizmo = gizmo; gizmo.SetFocus(true); }        // else: registered, NEVER focused
```

| | |
|---|---|
| ✅ **intentional** | one exclusive holder — `gizmo-input-focus-design.md` §6.2: *"the terminal would have no honest way to choose … we prevent that situation entirely on the backend"* |
| 🔴🔴 **TWO ARBITERS** | 📐 `GlobalGizmoManager._focusedGizmo` *(`:31`)* and `DataDrivenGizmoSystem._focusedGizmo` *(`:65`)* are **independent** — no shared state, same first-come guard. ⇒ both can hold "exclusive" focus at once |
| 🔴 **not a decision** | the **denial is silent**, and there is **no suspend/resume**. ⇒ *"jump to another tool and come back"* is **half**-implemented: the caller's control flow resumes *(`TaskCompletionSource` + `ct.Register`)*, the **previous tool does not** |

### 3.5 Exclusive input — **the mechanism EXISTS; the arbitration is what is missing**

🔒 **"Only the top tool receives input" is a first-class primitive**: `InputCaptureBinding`.

| bit | meaning | effect at the terminal |
|:--:|---|---|
| `ConditionMask & 1` | **exclusive** | ⭐ **spatial hit-testing is SUPPRESSED** |
| `ConditionMask & 2` | **raw input** | ⭐ **all raw HW events route to the capturing token** |

⇒ ✅ **A tool stack needs NO new input primitive.** ⛔ What it needs is the two things below.

🔴 **But the terminal takes the FIRST binding and stops** *(`DebugGizmoLayer.cs:118-134`)*:

```csharp
if (prim.Shape != DebugPrimitiveShape.InputCaptureBinding) continue;
…
break;                    // 🔴 first in buffer order wins. No arbitration, no report.
```

⇒ ⚠⚠ **With two arbiters, raw-input capture goes to whichever system EMITS EARLIER**, while the loser
still receives the typed events *(`UXI-07`'s bus-side defect)* ⇒ 🔴 **one tool's input can split across
two tools**, silently. 📌 `gizmo-input-focus-design.md` §6.2 predicted precisely this and said the backend
must prevent it — ⛔ **the prevention is the missing piece**, because there are two backends-within-the-backend.

| for a tool stack | status |
|---|---|
| **exclusive input routing** | ✅ **built** — `InputCaptureBinding` |
| **ONE arbiter deciding who is top** | 🔴 **absent** — two independent slots |
| **suspend / resume of the displaced tool** | 🔴 **absent** — the slot is first-come; teardown DESTROYS |

⇒ 🔒 **`UXI-07`'s single `IToolController` closes the first two at once**: one arbiter ⇒ one capture binding
per frame ⇒ the terminal's `break` becomes **correct rather than arbitrary**.

⚠ **`CancelInteractiveTools()` destroys only the ON-DEMAND gizmos** — one that is neither exclusive-focus
nor raw-input *(e.g. the layer control)* is **permanent** and survives a perspective switch.

---

## 4. The TO-BE

### 4.1 Rendering — one projector, two injected collaborators

```mermaid
classDiagram
    class EntityPresentationGizmo {
        <<ONE class - replaces 3>>
        +Draw(view, entity, builder)
    }
    class IGizmoVisibilityPolicy {
        <<interface - ALREADY EXISTS>>
        +IsEntityVisible(view, entity)
    }
    class IEntityConditionProvider {
        <<new - the damage-state half>>
        +uint Compute(view, entity)
    }
    class MapPresentationRegistry {
        <<S1 - DONE>>
        +RegisterAll(world)
    }
    class MapInteractionPack {
        <<S2 - constructs, never schedules>>
        +Build(ctx) MapInteraction
    }

    EntityPresentationGizmo --> IGizmoVisibilityPolicy : injected
    EntityPresentationGizmo --> IEntityConditionProvider : injected
    MapInteractionPack ..> EntityPresentationGizmo : constructs
    MapPresentationRegistry ..> EntityPresentationGizmo : provides its inputs
```

🔒 **Every line of the projector is shared; only the two injected instances differ, and that is
CONFIGURATION** *(`R-137`)*. ⛔ **The `[GizmoProjector]` attribute declares the MINIMUM** —
`SimTransform` + `NetworkIdentity`. ⚠ Listing `CullingState` there would make the query match nothing on
SimHost and CGF and **silently empty their maps**.

### 4.2 Interaction — the tool stack, restored in the BACKEND

```mermaid
stateDiagram-v2
    [*] --> NullModal : Select is a real state
    NullModal --> ModalActive : PushModal(rotate)
    ModalActive --> Suspended : PushModal(pickPoint)
    Suspended --> ModalActive : dispose - pops and RESUMES
    ModalActive --> NullModal : Cancel - pops one level
    ModalActive --> NullModal : action with CancelsModalTool
```

> ⭐⭐⭐ **CORRECTED `2026-09-19` — THIS SECTION IS NO LONGER "TO-BE". IT IS BUILT.** The table below used to
> mark every element *"NOT-BUILT"*. ⛔ All of them shipped with `UXI-07` on `2026-09-09`.

| element | state, measured `2026-09-19` |
|---|---|
| `IToolController` · `ActiveModal` · `ModalStack` · `PushModal` *("SUSPENDS the top; dispose pops & resumes")* · `Cancel` *("pops ONE level")* | ✅ **BUILT** — `Hrot.Presentation/ScenarioEditor/Tools/ToolController.cs`. ⭐⭐ **`PushModal`'s suspend/resume was OPERATOR-CONFIRMED** *(`2026-09-09`: a picker armed over a half-drawn shape left it drawn and live — the first human verification of the capability)* |
| `ToolDescriptor { Id, Label, Modality, ShowOnToolbar, ToggleOnReactivate }` | ✅ **BUILT** — ⚠ **but `ShowOnToolbar` is set on 6 descriptors and READ BY 0 consumers**; nothing binds `ActiveModalChanged`. That is `UXI-07` steps 5–6, still open *(`CE-259m`)* |
| `CancelsModalTool` on the **action**, not the tool | `UXI-07`, corrected `2026-08-10` — *"must be driven by focus changes only"* |

⚠ **"Suspend ≠ deactivate" is RESOLVED, and the resolution is worth keeping.** This section used to warn
that *"both current teardown paths destroy the gizmo; a stack needs a suspend that preserves state."*
⭐ That suspend now exists — `GizmoFocusRegistry.Suspend()` is `SetFocus(false)` **without** the `Dispose()`,
and the gizmo stays registered so it keeps drawing. ⛔ The pop needs `CancelFocused()` *(one holder)*, **not**
`CancelInteractiveTools()` *(a sweep)* — conflating them destroyed the tool the push had just suspended, and
a rail now pins it. 📄 [`designs/gizmos-1/gizmo-input-focus-design.md`](designs/gizmos-1/gizmo-input-focus-design.md) §6.2b.

### 4.3 Who owns what

| area | owner |
|---|---|
| projectors, their inputs, construction, declaration, policy/settings | **`UXI-23`** `S1`–`S4` |
| tools, modality, the modal stack, action→tool routing | **`UXI-07`** |
| the wire contract (`GizmoTypeId`) | ⚠ **joint** — pin it before either merges classes |
| the action half | ⚠ **joint** — `UXI-23` `S5` **after** `UXI-07` migration steps 3–4 |

---

## 5. The risk register — **every item is SILENT when hit**

| # | risk | guard |
|---|---|---|
| 1 | `[GizmoProjector]` / `RequiredComponents` lists an optional input | declare the minimum; check optional capability in the collaborator |
| 2 | `isSelectedPredicate` collapsed to one value | stays a per-host parameter — IG needs *always*, the editor needs *selected* |
| 3 | 🔴 **`GizmoTypeId` changes on rename/merge** | pin it as an explicit constant **first**; rail the value. ⚠ cross-node only |
| 4 | teardown stops cancelling both managers | keep both `CancelInteractiveTools()` calls |
| 5 | a merged gizmo declares `RequiresExclusiveFocus` and steals focus | treat the two focus flags as contract |
| 6 | permanent/on-demand is **derived** from those flags | rail the classification per gizmo type |
| 7 | the drain's `Func<>` resolvers captured into fields | keep them lazy — the editor creates selection/camera **after** `Initialize()` |
| 8 | ⚠ **a refused focus is not reported** | make `Register` report it, using the drain's unserviceable pattern |

---

## 6. Sources

| | |
|---|---|
| [`UX_Feature_Map_Parity.md`](UX/UX_Feature_Map_Parity.md) | `UXI-23` — the map slices `S1`–`S5`, and §3.9a–i |
| [`UX_Feature_Tool_Model.md`](UX/UX_Feature_Tool_Model.md) | `UXI-07` — the tool model and the modal stack |
| [`gizmo-input-focus-design.md`](designs/gizmos-1/gizmo-input-focus-design.md) | the backend-driven focus architecture *(marked "Design proposal")* |
| [`RULINGS.md`](blueprints/RULINGS.md) | `R-137` — unification may not cost a feature |
