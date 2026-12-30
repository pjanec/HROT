<!--STATUS
state: LIVE
build-state: BUILDING
updated: 2026-10-22 (§9 CE-1247 — the Summary view on every host, the IG's Entity Properties window retired; §8 BP-515 — tabs or stacked headers, a request for a view; DS-7 amended: Properties… opens Details on EVERY ECS host, canvas-context-menu-design §12)
current-answer: sections 1-7. Section 1 is the PLACEMENT SPEC (where every type lives and
  who owns it); section 6 is the task breakdown; SECTION 7 IS THE TARGET STATE for the one shell
  (user ruling 2026-08-22) and re-stages BP-399 against it. L0-L5 are BUILT (L3 partial: 4 views
  migrated, its remaining rows are BP-399, re-staged in §7.6); L6 is RE-STAGED as-built (see §6 L6
  and its sequence). Everything from "## HISTORY" down is the record of how the answer was reached.
stale-below: "## HISTORY" and everything under it. Do NOT quote it as the design.
known-rot: §8's three diagrams and its as-built paragraph describe DS-7's SUPERSEDED request/answer shape (ShowEntityPropertiesEvent, FrameStarted, Answer) — the live picture is canvas-context-menu-design §12.
  §1's "Hrot.Presentation and Hrot.Editor.AiShared do not reference each other" is STALE — AiShared references
  Presentation (CE-046, `Hrot.Editor.AiShared.csproj:37`); found 2026-10-22 for §8. L6's original wording (entity already-in-context, brain-equipped predicate exists,
  L6.1 as one item) was corrected 2026-08-22 in §6 L6 against the as-built; the prior phrasing is in HISTORY.
  §6 L3's "Node properties" row is SUPERSEDED BY §7.6 (see §7.7): it named two sources and no order.
  §4's BlueprintDetailsWindow row stands but §7.3 turns it into a dated, ordered commitment.
known-conflict: Q38's live answer says "RuntimeInspectorWindow IS the shell". Section 1
  places the shell in AiDetailsWindow's line instead: the WINDOW's chrome is reusable, its
  PANE REGISTRY keys on asset kind, and R-112 rules that a feed difference. Stated here
  rather than silently changed.
known-rot: ⭐ RESOLVED 2026-09-21 — §4's closed question Q-iii ("RuntimeInspectorWindow DISSOLVES:
  3 panes -> 3 predicated views") had been only HALF applied: the three views existed AND the
  window still drew the same panes by an AssetKind lookup. CE-303 deleted the window, moved
  RegisterPane to PerspectiveWorkspaceRegistrar.RegisterRuntimePane, and gave
  IRuntimeInspectorPane.Draw a DetailsContext — which is what lets a pinned runtime view honour
  its frozen entity. As-built in DESIGN_Editor_Entity_Selection_Source.md §12.
related-designs:
  - ../UX/DESIGN_Action_Catalogue.md — DetailsViewDescriptor gains the catalogue's Requires / Modes / Level (stage A7); DetailsContext carries EditingMode (Q1)
  - ../UX/DESIGN_Editing_UX.md — OWNS which tabs exist, what goes in them and their UX (the editing-UX review, R-4118/R-4119); this doc owns the machinery
  - docs/DESIGN_Behaviour_Debugging.md — registers the per-node Runtime view and the Variables view (DBG-4, DBG-5)
  - ../DESIGN_Entity_Brain_View.md — adds the details.brain view to every host's bundle
  - ../designs/gizmos-1/canvas-context-menu-design.md — §12 (CE-1150): the Properties… action opens THIS shell on every ECS host (EntityDetailsBundle) — DS-7 below
  - docs/DESIGN_Orders_Params_Entity_Classes.md — a possible asset-level view for params DTO / classes
  - Architect_Question_90_Unit_Orders_Carry_Capacity.md — §2.3e (lean): a shared asset-level view details.behaviour (HasAsset) for the params type (own / an order DTO) and the asset's entity Classes, registered by the BTree, HSM and blueprint editors
  - docs/blueprints/DESIGN_Editor_Entity_Selection_Source.md — names WHAT FILLS the Live arm of
    IDetailsContextSource (the unified entity selection) and carries the ruling that two more
    surfaces become details views. It does NOT redraw this file's Live/Frozen mechanism.
  - docs/UX/UX_Feature_Selection.md — owns UXI-11, the unified entity selection those views follow.
-->
# ⭐⭐⭐ DESIGN — **the Details panel: one shell, N views, chosen by a predicate**

⭐ **The HOW for rulings already made** — 📄 [`Q38`](Architect_Question_38_One_Details_Panel.md) ·
📄 [`Q47`](Architect_Question_47_The_Entity_Context.md) · `R-98`–`R-122`.
⚠ **`R-27` gates the BUILD on the visual check.** ⛔ No batch dispatches until it passes.

---

## 1. ⭐⭐⭐ WHERE IT LIVES — **the placement spec**

```mermaid
graph TD
    subgraph ROOT["Hrot.Editor — composition root"]
        ES["EditorSubsystem<br/>builds 4 workspaces"]
        SA["Scenario/ adapters<br/>Components · Mission plan"]
    end
    subgraph AI["Hrot.Editor.AiShared"]
        SH["Shell/ — NEW<br/>DetailsContext · Descriptor<br/>Registry · Workspace · Windows"]
        SS["EditorSelectionStore"]
        VS["VariableDetailsSection"]
    end
    subgraph PRES["Hrot.Presentation"]
        MP["MissionPanel"]
        SIS["SelectionInteractionSystem"]
        SRS["SelectionRenderSystem<br/>+ 2 gizmos"]
    end
    subgraph FDP["Fdp.Presentation"]
        WM["WindowManager<br/>ManagedWindow"]
        EIP["EntityInspectorPanel"]
    end
    subgraph CORE["Hrot.Core / Fdp.Core"]
        WORLD["ECS World"]
        SST["SelectionState<br/>IsSelected · IsPrimary"]
    end

    ES --> SH
    ES --> SS
    SA --> SH
    SA --> MP
    SA --> EIP
    SH --> WM
    SH --> SS
    VS --> SH
    MP --> WM
    EIP --> WM
    SIS -- writes --> SST
    SRS -- reads --> SST
    SH -- reads --> SST
    WORLD --- SST

    style SH fill:#fdeaea,stroke:#c0392b
    style SA fill:#fdeaea,stroke:#c0392b
    style SST fill:#e8f4ea,stroke:#2e7d4f
```

⛔ **`Hrot.Presentation` and `AiShared` do NOT reference each other** — ⭐ that is why the scenario
adapters live in `Hrot.Editor`, the only assembly that already sees both. ⇒ **zero new projects.**

### ⭐⭐ Every type, its home, its owner, its lifetime

| type | assembly · path | ⭐ constructed by | lives for |
|---|---|---|---|
| ⭐⭐⭐ **`SelectionState`** *(the ENTITY selection)* | ✅ **`Hrot.Core`** · `Components/Map/SelectionState.cs` | ⭐ the **ECS World** — a component on the entity | the entity |
| ⭐⭐ **`EditorSelectionStore`** *(asset · sub-selection · focus)* | ✅ `Hrot.Editor.AiShared` · `Selection/` | `EditorSubsystem:626`–`:628` | ⭐⭐ **the session — before any window exists** |
| **`DetailsContext`** | 🆕 `Hrot.Editor.AiShared` · `Shell/` | rebuilt by the workspace when the store fires | one frame's read |
| **`DetailsViewDescriptor`** · **`DetailsViewRegistry`** | 🆕 `Hrot.Editor.AiShared` · `Shell/` | the workspace, at registration | the session |
| **`PerspectiveWorkspace`** *(store + registry + claim chain)* | 🆕 `Hrot.Editor.AiShared` · `Shell/` | ⭐ `EditorSubsystem`, **one per perspective ×4** | the session |
| **`DetailsWindow`** *(the shell)* · **`DetailsViewWindow`** *(float / pin)* | 🆕 `Hrot.Editor.AiShared` · `Shell/` | the composition root · the pin/float gesture | the layout |
| **`IDetailsViewInstance`** implementations | ⭐ **beside the panel each one wraps** | ⭐⭐ **its HOST** — `Create()` per host | its host |
| **scenario view adapters** *(Components · Mission plan)* | 🆕 **`Hrot.Editor`** · `Scenario/` | `EditorSubsystem` | the session |
| `MissionPanel` · `SelectionInteractionSystem` · the three selection renderers | ✅ `Hrot.Presentation` — **unchanged, and it never learns about Details** | — | — |
| `WindowManager` · `ManagedWindow` · `EntityInspectorPanel` · `ComponentEditWindow` | ✅ `Fdp.Presentation` — **unchanged** | — | — |

### ⭐⭐ Why those homes — **measured from the `.csproj` graph, and it needs ZERO new projects**

| 📐 fact | ⇒ |
|---|---|
| `Hrot.Editor.AiShared` → `Fdp.Presentation`, `Fdp.Core` | ⭐ the Shell can use `WindowManager` and `Entity` |
| `Hrot.Blueprints.Editor` · `BTree.Editor` · `Hsm.Editor` · `Utility.Editor` · `Hrot.Editor` → **`AiShared`** | ⭐ **every AI host already sees `Shell/` with no new reference** |
| ⛔ `Hrot.Presentation` ↮ `AiShared` — **neither references the other** | ⭐⭐ so scenario panels **cannot** implement a Shell interface… |
| ⭐⭐⭐ `Hrot.Editor` → **BOTH** `AiShared` **and** `Hrot.Presentation` | …⇒ ⭐⭐ **the scenario adapters live in the composition root**, the only assembly that sees both sides. ⛔ **No new project, and `Hrot.Presentation` stays clean** |

> ⚠ **One honest wart:** ⭐ the Shell is perspective-generic, and it is living in an assembly called
> **`AiShared`**. ⛔ **A rename is NOT part of this design** — it is mechanical, touches ~10 `.csproj`
> files, and buys nothing today. ⭐ **The trigger to do it:** the first non-editor host that needs the
> Shell. Until then the misnomer is cheaper than the churn *(📌 `R-13`)*.

### ⭐⭐ Where the DATA is — **the one-line answer per axis**

| axis | ⭐ owned by | ⛔ NOT owned by |
|---|---|---|
| **entity selection** | ⭐⭐⭐ **the ECS World**, on the entity *(`SelectionState`)* | ⛔ `EntityInspectorPanel`'s `HashSet` · ⛔ `SharedEntitySelection`'s cell — **both deleted** |
| **canvas sub-selection** | `EditorSelectionStore`, keyed by `AssetId` | ⛔ any window |
| **focus** | `EditorSelectionStore.FocusedSurface` *(a latch)* | ⛔ any window |
| **the asset** | the document manager | — |
| **the run state / mode** | `IDebugSessionRegistry` | — |
| ⭐ **an uncommitted edit buffer / a cache / a scroll position** | ⭐⭐ **the view instance — legitimately** | — |

---

## 2. ⭐⭐ THE TYPES — **class diagram**

```mermaid
classDiagram
    direction LR

    class DetailsContext {
        <<record>>
        +SelectionOrigin Focus
        +IReadOnlyList~IAssetSubSelection~ Selection
        +IReadOnlyList~Entity~ Entities
        +IEditableAsset Asset
        +string Perspective
        +VariableRunState Mode
    }
    class DetailsViewDescriptor {
        <<record>>
        +string Id
        +string Title
        +int Rank
        +AppliesTo(DetailsContext) bool
        +Create() IDetailsViewInstance
    }
    class IDetailsViewInstance {
        <<interface>>
        +Draw(DetailsContext, string) void
        +Dispose() void
    }
    class DetailsViewRegistry {
        +Add(DetailsViewDescriptor) void
        +OfferSet(DetailsContext) IReadOnlyList~DetailsViewDescriptor~
        +Default(DetailsContext) DetailsViewDescriptor
    }
    class IDetailsContextSource {
        <<interface>>
        +Current() DetailsContext
    }
    class LiveContextSource {
        +Current() DetailsContext
    }
    class FrozenContextSource {
        -DetailsContext snapshot
        +Current() DetailsContext
    }
    class PerspectiveWorkspace {
        +string Perspective
        +Register(ManagedWindow) void
        +BuildContext() DetailsContext
    }
    class EditorSelectionStore {
        +IEditableAsset ActiveAsset
        +IReadOnlyList~IAssetSubSelection~ ActiveSubSelections
        +SelectionOrigin FocusedSurface
        +OnSelectionChanged
    }
    class World {
        <<ECS>>
        +Query~SelectionState~() IEnumerable~Entity~
    }
    class SelectionState {
        <<component>>
        +bool IsSelected
        +bool IsPrimarySelection
    }
    class ManagedWindow {
        <<abstract>>
        +bool IsVolatile
        +DrawClientArea() void
    }
    class DetailsWindow {
        <<docked shell>>
        +DrawClientArea() void
    }
    class DetailsViewWindow {
        <<float or pin>>
        +DrawClientArea() void
    }

    class ScenarioComponentsView {
        <<comp-root adapter>>
        +Draw(DetailsContext, string) void
    }
    class ScenarioMissionView {
        <<comp-root adapter>>
        +MissionPanel Panel
        +Draw(DetailsContext, string) void
    }
    class EntityInspectorPanel {
        <<Fdp.Presentation, existing>>
        +DrawComponentsFor(IInspectableSession, Entity) void
    }
    class MissionPanel {
        <<Hrot.Presentation, existing>>
        +int SelectedEntityId
        +DrawContent(IMissionEditorService, IMapPickService) void
    }

    ManagedWindow <|-- DetailsWindow
    ManagedWindow <|-- DetailsViewWindow
    IDetailsContextSource <|.. LiveContextSource
    IDetailsContextSource <|.. FrozenContextSource

    PerspectiveWorkspace *-- DetailsViewRegistry
    PerspectiveWorkspace o-- EditorSelectionStore
    PerspectiveWorkspace ..> World : reads entity selection
    PerspectiveWorkspace ..> DetailsContext : builds
    World o-- "0..*" SelectionState

    DetailsViewRegistry o-- "0..*" DetailsViewDescriptor
    DetailsViewDescriptor ..> IDetailsViewInstance : creates
    LiveContextSource o-- PerspectiveWorkspace

    DetailsWindow o-- DetailsViewRegistry
    DetailsWindow o-- IDetailsContextSource
    DetailsWindow *-- "0..1" IDetailsViewInstance
    DetailsViewWindow o-- DetailsViewDescriptor
    DetailsViewWindow o-- IDetailsContextSource
    DetailsViewWindow *-- "1" IDetailsViewInstance

    IDetailsViewInstance <|.. ScenarioComponentsView
    IDetailsViewInstance <|.. ScenarioMissionView
    ScenarioComponentsView o-- EntityInspectorPanel : borrows the root's
    ScenarioMissionView *-- "1" MissionPanel : owns its own
```

⭐⭐ **The `o--` vs `*--` on the last two lines is the whole `L6.3`/`L6.4` asymmetry, and it is
MEASURED** *(as-built (e))*: the root wires ~60 lines into its one `EntityInspectorPanel`, so the
Components view must borrow it; it wires **nothing** into a `MissionPanel` after construction, and the
update loop writes that panel's `SelectedEntityId` from the LEGACY selection every frame — ⛔ so the
Mission view owns a private one instead of fighting for the property.

| ⭐ what the diagram asserts | |
|---|---|
| ⭐⭐⭐ **the two window classes differ ONLY in `IDetailsContextSource`** | `Live` ⇒ docked or contextual float · `Frozen` ⇒ pin *(`R-119`)* |
| ⭐⭐ **the registry holds DESCRIPTORS; each window COMPOSES its own instance** | ⛔ no view instance is shared ⇒ ⛔ no arbitration *(`R-120`)* |
| ⭐⭐ **`SelectionState` hangs off `World`, not off any window** | *(`R-122`)* |
| ⭐ **only the workspace builds a context** | ⛔ no window reads the store directly |

### ⭐ The three hosting modes

| mode | context source | window | predicate false ⇒ | layout save |
|---|---|---|---|---|
| **DOCKED** | `Live` | the shell, one view at a time | falls back by `Rank` | ✅ |
| ⭐⭐ **FLOAT — contextual** | `Live` | its own window, anywhere | ⭐⭐ **stays open, grey line** | ✅ **persists** |
| **FLOAT — pinned** *(`R-100`)* | `Frozen` | its own window, titled | n/a | ⛔ `IsVolatile` |

---

## 2b. ⭐⭐⭐ BEHAVIOUR — **sequence diagrams**

### ⭐ A marquee selection reaches the panel — **and finds no view** *(`R-117`, `R-118`)*

```mermaid
sequenceDiagram
    autonumber
    actor U as Designer
    participant C as Canvas
    participant B as SelectionBridge
    participant S as EditorSelectionStore
    participant W as PerspectiveWorkspace
    participant R as DetailsViewRegistry
    participant D as DetailsWindow

    U->>C: marquee over 2 nodes
    C->>B: AfterDraw(selection)
    Note over B: maps ALL nodes.<br/>No Count filter (R-118)
    B->>S: ActiveSubSelections = [n1, n2]
    S-->>W: OnSelectionChanged
    D->>W: BuildContext()
    W->>S: read focus + selection
    W-->>D: ctx (2 items)
    D->>R: OfferSet(ctx)
    loop each descriptor
        R->>R: AppliesTo(ctx)
    end
    R-->>D: [] empty
    D->>D: draw grey line
    Note over D: "intentionally empty<br/>for the current selection"
```

### ⛔ A PAN must change nothing — **the defect `L0.2` fixes**

```mermaid
sequenceDiagram
    autonumber
    actor U as Designer
    participant B as SelectionBridge
    participant S as EditorSelectionStore
    participant D as DetailsWindow

    U->>B: pan (selection unchanged)
    rect rgb(253, 234, 234)
        Note over B,S: TODAY — Count != 1 returns null
        B->>S: ActiveSubSelection = null
        S-->>D: OnSelectionChanged
        D->>D: node LOST
    end
    rect rgb(232, 244, 234)
        Note over B,S: AFTER L0.2 — the same set is written
        B->>S: ActiveSubSelections = [n1]
        S->>S: Equals(current) - no event
        Note over D: unchanged, no repaint
    end
```

### ⭐⭐ Opening a CONTEXTUAL float, and a later context that rejects it *(`R-119`)*

```mermaid
sequenceDiagram
    autonumber
    actor U as Designer
    participant D as DetailsWindow
    participant F as DetailsViewWindow
    participant WM as WindowManager
    participant W as PerspectiveWorkspace

    U->>D: "open in own window"
    D->>F: new(descriptor, LiveContextSource)
    Note over F: IsVolatile = false<br/>persisted in the layout
    F->>F: instance = descriptor.Create()
    D->>WM: RegisterWindow(F)

    loop every frame
        F->>W: BuildContext()
        W-->>F: ctx
        alt descriptor.AppliesTo(ctx)
            F->>F: instance.Draw(ctx)
        else predicate false
            F->>F: draw grey line
        end
    end
```

### ⭐ PINNING — **frozen context, and a duplicate FOCUSES** *(`R-100`)*

```mermaid
sequenceDiagram
    autonumber
    actor U as Designer
    participant D as DetailsWindow
    participant WM as WindowManager
    participant P as DetailsViewWindow

    U->>D: pin
    D->>D: snapshot = current ctx
    D->>D: id = viewId + assetId + selectionKey
    D->>WM: TryGetWindow(id)
    alt already pinned
        WM-->>D: found
        D->>WM: FocusWindow(id)
    else new pin
        D->>P: new(descriptor, Frozen(snapshot))
        Note over P: IsVolatile = true<br/>excluded from the layout save
        D->>WM: RegisterWindow(P)
    end
```

### ⭐ The toolbar's remembered pick — **state**

```mermaid
stateDiagram-v2
    [*] --> RankDefault
    RankDefault --> UserPick : designer clicks a toggle
    UserPick --> UserPick : context changes, pick still applies
    UserPick --> RankDefault : pick no longer applies
    RankDefault --> EmptyOffer : offer set is empty
    EmptyOffer --> RankDefault : a view applies again

    note right of RankDefault
        highest Rank that applies
    end note
    note right of EmptyOffer
        grey line - never blank (R-117)
    end note
```

⭐ The pick is remembered per **`(Perspective, AssetId, selection SHAPE)`** — see below.

### ⭐ The context key — what "remember my pick" is keyed on

`(Perspective, AssetId, selection SHAPE)`. ⭐ Node A → node B keeps the view; a variable pick remembers
its own. ⛔ When the chosen view stops applying, fall back by `Rank` — ⛔ **never to a blank panel.**

---

## 3. ⭐⭐ THE RULES — **ruling → mechanism, one line each**

| ruling | ⭐ mechanism in this design |
|---|---|
| `R-98` toolbar is a panel switch | offer set from the predicates; default by `Rank`; user's pick remembered per §2's key |
| `R-100` a pin is one titled, volatile instance | `DetailsViewWindow` + frozen context; `TryGetWindow` ⇒ focus a duplicate |
| `R-110` Details in all perspectives, pluggable | `PerspectiveWorkspace` ×4 |
| `R-111` the mode joins the context | `DetailsContext.Mode`; one view, many modes |
| `R-112` "is it about the selection?" | ⛔ **`AssetKind` is never a view key** — a host says so in its own predicate |
| `R-115` context = focus + selection | two independent fields; a pan writes the same set ⇒ same context |
| `R-116` the predicate ships with the view | `DetailsViewDescriptor.AppliesTo` |
| `R-117` a blank panel is a defect | the grey line, at **two** sites: empty offer set · a float whose predicate is false |
| `R-118` the bridge reports, never filters | `MapSelection` → a list; ⭐ the `Count != 1` rule reappears in **one** predicate |
| `R-119` three hosting modes | one window class, one parameter |
| `R-120` a view owns no shared state | descriptor + factory; ⛔ no `Instanceable`, no arbitration |
| `R-121` all four perspectives built alike | `PerspectiveWorkspace` extracted from the registrar's generic half |
| `R-122` entity selection is on the entity | the context reads the World |

---

## 4. ⭐⭐ WHICH SHELL — **three candidates, measured**

| candidate | 📐 | verdict |
|---|---|---|
| `RuntimeInspectorWindow` *(57 ln)* | chrome + `_panes.Find(p => p.TargetKind == asset.Kind)` | ⭐ chrome reusable · ⛔ **registry on the wrong axis** *(`R-112`)* ⇒ **dissolves**: 3 panes → 3 predicated views, chrome → mode-conditional content *(approved)* |
| ⭐⭐ **`AiDetailsWindow`** | one arm, per-perspective, does not claim focus | ⭐⭐⭐ **grow this into `DetailsWindow`** |
| `BlueprintDetailsWindow` *(350 ln)* | two arms + hand-written focus arbitration, `sealed` | ⚠ both arms become views; ⭐ the registry does its arbitration generically |

---

## 5. ⭐⭐ WHAT THE "REGISTRY" IS, AND WHY SCENARIO NEEDS ONE *(`R-121`)*

📐 `PerspectiveWorkspaceRegistrar` fuses **two things**:

| half | what | generic? |
|---|---|---|
| ⭐⭐ **wiring hub** — `RegisterExtraWindow` | a **claim chain**, 9 × `if (window is IX)`; ⭐ windows self-wire, the root passes nothing extra | ✅ **fully** |
| ⚠ **service bag** — the constructor | 21 params: validators · breakpoints · aggregator · facet drawers · live provider/writer | ⛔ AI-authoring only |

⛔ **The generic half is trapped inside the specific one** — which is why Scenario got a bespoke
*"scenario branch"*. ⇒ ⭐ extract **`PerspectiveWorkspace`**; the registrar keeps its bag; **Scenario gets
a workspace carrying scenario services.** ⭐ **Same mechanism, different contents.**

⚠ **The key is inconsistent too:** it is `"Editor"`, relabelled `"Scenario"` *(`EditorSubsystem:3612`)*.
⇒ rename it — ⛔ **with a load migration**, because `CurrentPerspective` and every `OwningPerspective`
are **persisted** and a bare rename silently resets layouts.

> 📐 **AS-BUILT `2026-08-22`:** `PerspectiveWorkspace` **does NOT exist yet** — `PerspectiveWorkspaceRegistrar`
> still holds the registry *(`.DetailsViews`)*, the `LiveContextSource` builder lambda, the entity source
> *(`.EntitySelection`)* and the `IDetailsViewSource` claim chain directly *(the `L1`/`L2` "stated placement
> deviation")*. ⭐ **`L6.1a` is the extraction** *(§6)*, and it is split from the risky key rename *(now
> `L6.1b`, deferred)*. ⚠ **The rename is COSMETIC today** — a `RegisterPerspectiveLabel("Editor","Scenario")`
> map; the persisted key is still `"Editor"`, so the workspace can be stood up on Scenario without touching it.

---

## 6. ⭐⭐⭐ THE LAYERS — **the task breakdown**

⭐ Each layer is independently shippable and independently railable. ⭐ Every task's rail asserts on a
**store or a returned model** — 📌 `R-21`/`R-62`: the draw is unrailed by construction.

### `L0` — the context *(no UI change)*

| # | task | 📐 seam |
|---|---|---|
| `L0.1` | **selection SET on the store** — `ActiveSubSelections`; `ActiveSubSelection` becomes the derived single | ⭐ every existing reader unchanged |
| ⭐⭐ `L0.2` | ⛔ **the bridge REPORTS, never filters** *(`R-118`)* — map every selected node; empty list only when nothing is selected; an unresolvable node is **dropped**, not fatal | `Blueprint:57` · `BTree:61` · `Hsm:79` — ⭐ three refusals **deleted**, ⛔ not unified. ⚠ **highest-risk task** |
| `L0.3` | `DetailsContext` + the builder | all five sources present |
| `L0.4` | ⛔ **entity selection: DELETE two copies**, read `SelectionState` from the World *(`R-122`)* | ⚠ return the **same list instance** when unchanged, or every view rebuilds per frame |
| **rail** | a marquee of two yields a 2-item context; **a pan yields the same context object as the frame before** | 📌 `M-22` |

### `L1` — the registry *(no UI change)*

`L1.1` descriptor + instance + registry · `L1.2` registration through the existing claim chain
*(⛔ no new root argument — `R-67`)* · `L1.3` `VariableDetailsSection` becomes the first descriptor ·
`L1.4` the node-properties predicate carries `L0.2`'s deleted rule: `ctx.Selection is [BlueprintNodeSelection]`.
**Rail:** the offer set for a measured context, on the **production-built** registry.

### `L2` — the shell *(first visible layer)*

`L2.1` `AiDetailsWindow` → `DetailsWindow` · `L2.2` the toolbar · `L2.3` ⛔ **the grey empty state**,
replacing `AiDetailsWindow:128` and `RuntimeInspectorWindow:54`/`:67`.
**Rail:** an empty offer set returns the grey string.

### `L3` — migrate the views *(all parallel — ⭐ the delegation layer)*

| view | from | predicate |
|---|---|---|
| Variables | `VariableDetailsSection` | outline focus ∧ variable rows |
| ⛔ **Node properties** | `BlueprintDetailsWindow`'s node arm · `InspectorWindow` *(697 ln, 4 arms)* | exactly one node — ⛔ **do not delegate this one** |
| Runtime | the 3 `RuntimeInspectorPane`s | `Mode != Planning` ∧ its asset kind |
| Layout / byte budget · Asset settings | `BlackboardAuthoringWindow` | asset context |
| Diagnostics | `VariablesPanelControl`'s host | asset context |
| Graph signature | `GraphSignatureWindow` *(388 ln)* | Blueprint ∧ a graph row |
| Utility | `InspectorWindow`'s utility arm | utility node / consideration |
| ⛔ Parameter sync | `PARAMETER SYNCHRONIZATION` | ⚠ **LAST** — after the orchestrator wiring *(`R-99`)* |

### `L4` — float and pin *(needs `L1`, not `L2`)*

`L4.1` `DetailsViewWindow(descriptor, contextSource)` · `L4.2` **contextual float** — live context,
`IsVolatile = false`, stable id · `L4.3` **pin** — frozen, `IsVolatile = true` · `L4.4` entry points
*(toolbar affordance + the View menu, so a float is reachable with Details closed)*.
⚠ **A float is restored into contexts that reject it** — that is ordinary, and the grey line is the
answer; ⛔ it may hold **no reference captured at open time**.

### `L5` — retire *(per item, after its replacement is live)*

⭐⭐ **`L4.2` makes retirement lossless** — folding a standalone window into a toolbar no longer removes a
designer's floating placement.
**Retire:** `WatchPanelWindow` *(`R-113`)* · `LiveBlackboardPanel` *(`R-114`)* · `BlueprintVariablesWindow` ·
`BlueprintVariablesManagedWindow` · `InspectorWindow` *(Blueprints)*.
⚠ **MOVED, not retired:** the breakpoint-watch list → Breakpoints *(`Q44`)*.
⛔ **Stays standalone:** `AiWatchWindow` — a curated list kept across selections *(`R-112`)*.

### `L6` — Scenario + the entity context *(`Q47`)* — ⭐⭐ **RE-STAGED `2026-08-22`, as-built reconciled**

⚠⚠ **The as-built moved three premises this section rested on — measured `2026-08-22`, folded in here
per obligation ⑤** *(prior wording moved to `## ⛔ HISTORY`)*:

| # | ⛔ what L6 assumed | 📐 as-built truth |
|---|---|---|
| **a** | *"register the entity arm"* implies the entity is not yet in context | ✅ **`DetailsContext.Entities` ALREADY carries the selected entities** *(`L0.4`, from the World via `IEntitySelectionSource`)* — every AI perspective's builder populates it today. ⇒ ⛔ nothing to add to the context; what is missing is DESCRIPTORS that READ `ctx.Entities` |
| **b** | the views hang off the existing details panel | ⛔⛔ **the Scenario perspective has NO `PerspectiveWorkspaceRegistrar`, no `DetailsWindow`, no registry** — it uses a bespoke `RegisterPane` and `ResolveDocumentForCurrentPerspective` returns null for it. ⇒ ⭐ **the real work is STANDING UP a details host on Scenario**, which is exactly what extracting `PerspectiveWorkspace` enables |
| **c** | *"predicate = brain-equipped"* names an existing check | ⛔ **no `HasBrain`/`IsBrainEquipped` exists.** ⭐ The behavioural signal is `IMissionEditorService.GetMissionSnapshot`/`GetAvailableBehaviors` returning empty ⇒ `L6.5`'s helper writes the predicate FRESH |
| ⛔⛔ **d** *(added `2026-08-22`, from the build)* | *"the panel OWNS its selection via a `HashSet`"* ⇒ **DELETE it** | ⛔⛔ **`_selectedEntities` is a read-WRITE INTERACTION MODEL, not a cache.** 📐 `HandleRowClick` *(:409)* writes it in all three arms *(shift-range / ctrl-toggle / plain click)* and `Select All` writes it too. ⇒ **deleting it deletes multi-select interaction** unless clicks instead write `SelectionState` to the World — 📌 that is `UX_Feature_Selection.md`'s `UXI-11` migration, which `L0.4` put OUT OF SCOPE. ⭐ **And the deletion is not needed:** `DrawEntityDetails:530` shows the renderer takes the entity, so the adapter renders the World's entity without touching the `HashSet`. ⇒ ⭐⭐ **the deletion is `UXI-11`'s, not `L6.3`'s** |
| ⭐⭐ **e** *(added `2026-08-22`, from the build)* | both views *"wrap"* the editor's existing panel | ⭐ **BORROW vs OWN, decided per panel by what the root wires into it.** `EntityInspectorPanel` gets ~60 lines *(reflector · 2 buffer-view providers · serializer · mutation interceptor · edit-context factory)* ⇒ **borrowed**, or the view would render with none of it *(the `2026-08-16` silent-default shape)*. `MissionPanel` gets **nothing** after construction, and `EditorSubsystem.Update:1810–1823` writes its `SelectedEntityId` every frame from the LEGACY `DefaultSelectionState` ⇒ ⛔ **sharing it would make the view and the Mission Editor window overwrite each other within one frame** ⇒ **the Mission view OWNS a private panel** |

⭐⭐⭐ **And the risk is SPLIT** *(`no rush removals`)*: `L6.1` bundled a **persisted-key rename +
layout migration** *(§5: `"Editor"`→`"Scenario"`, which silently resets saved layouts)* with the
workspace extraction. ⛔ **These are separated.** The rename is `L6.1b`, DEFERRED to its own gated task —
the workspace and the entity views ship WITHOUT touching the persisted key.

#### ⭐ The optimal order — **each item independently gated; a STAGE GATE after the enabling refactor**

| stage | item | what | visible? |
|---|---|---|---|
| **1 · enabling** | ⭐⭐ **`L6.1a`** | **extract `PerspectiveWorkspace`** — split the registrar's GENERIC half *(the `DetailsViewRegistry`, the `LiveContextSource` builder, the entity source, the `IDetailsViewSource` claim chain)* from its 21-param AI service bag *(§5)*. ⛔ **Pure refactor of the THREE existing AI perspectives** *(BTree/HSM/Blueprint)* — no behaviour change, railed on the unchanged offer sets. ⭐ **STAGE GATE: all three perspectives still host their views before proceeding** | ⛔ no |
| **2 · the host** | ⭐⭐ **`L6.1c`** | **give the Scenario perspective a `PerspectiveWorkspace` + `DetailsWindow`**, built from SCENARIO services, not the AI bag. ⛔ Does NOT rename the persisted key *(`L6.1b`)*. + wire `WorldEntitySelectionSource` into its context builder so `ctx.Entities` flows on Scenario too *(the old `L6.2`, now trivial — the source already exists)* | ✅ **Scenario gains a details panel** |
| **3 · the views** | ⭐⭐ **`L6.5`** *(before `L6.4`)* | the **entity/component predicate helper** — `ctx.Entities is [{ }]` and the behavioural brain signal — so each entity-type view is a one-line predicate. ⛔ Built BEFORE the view that needs it | ⛔ no |
| **3 · the views** | ⭐⭐⭐ **`L6.3`** | **Components view** — an **adapter in the composition root** *(`Hrot.Editor`/`Scenario/` — the ONLY assembly seeing both `Fdp.Presentation`'s `EntityInspectorPanel` and `AiShared`'s `IDetailsViewSource`; §3's reference wall)* wrapping the FDP `EntityInspectorPanel`. ⭐ The adapter renders `ctx.Entities[0]` through `EntityInspectorPanel.DrawComponentsFor(session, entity)` — the renderer half **extracted** from `DrawEntityDetails` *(`R-13`)*, so the caller's entity is the one that lands. ⛔⛔ **The `HashSet` is NOT deleted — see as-built (d): it is `UXI-11`'s, not this item's**, and `EntityInspectorPanelMultiSelectTests` stays as it is | ✅ **Components in Scenario** |
| **3 · the views** | ⭐⭐⭐ **`L6.4`** | **Mission plan view** — an adapter *(same comp-root rule)* over `Hrot.Presentation`'s `MissionPanel`; it selects by `SelectedEntityId` — ⚠ an **int NETWORK id**, so the root supplies the `Entity`→`NetworkIdentity` translation *(one place, the same lookup `Update:1816` already does)*; predicate = `L6.5`'s brain signal. ⛔ **It OWNS a private `MissionPanel` rather than sharing the editor's — see as-built (e)** | ✅ **Mission in Scenario** |
| ⛔ **DEFERRED** | ⚠ **`L6.1b`** | the persisted-key rename `"Editor"`→`"Scenario"` **+ layout migration** — its own gated task *(silently resets layouts; §5)*. ⛔ **NOT in the L6 batch** | — |

⛔ **Out of scope:** `DerEntityInspectorPanel` *(IOS/ExCon only)*. ⛔ **Not this batch:** `BP-399` *(L3's
remaining AI-authoring views — Node properties/Utility/Parameter sync — a SEPARATE migration)*.

### ⭐ Dependency graph

```
L0.1 ─┬─ L0.2 ──┐
      └─ L0.3 ──┴─ L1.1 ─ L1.2 ─┬─ L1.3 / L1.4 ─ L2.1 ─ L2.2 ─ L2.3 ─┬─ L3.* (parallel) ─ L5.*
L0.4 ─────────────────────────── └─ L4.1 ─ L4.2 ─ L4.3 ─ L4.4 ────────┘
              (L6, re-staged 2026-08-22)   L6.1a ─ L6.1c ─ L6.5 ─┬─ L6.3
                                           [STAGE GATE]           └─ L6.4        (L6.1b deferred)
```

⭐ `L0` is the only bottleneck · ⭐ `L3` fans out completely · ⚠ `L6.1a` gates all of `Q47` and is the
enabling refactor — the STAGE GATE holds until the three AI perspectives still host their views.

### ⭐⭐ `L6` SEQUENCE — **the Scenario host builds a context, and the entity views are offered**

```mermaid
sequenceDiagram
    autonumber
    actor U as Designer
    participant Sc as Scenario canvas
    participant W as PerspectiveWorkspace (Scenario)
    participant Wo as World
    participant R as DetailsViewRegistry
    participant D as DetailsWindow (Scenario)
    participant CV as ComponentsView / MissionView

    U->>Sc: select an entity
    Sc->>Wo: SelectionState set on the entity
    D->>W: BuildContext()
    W->>Wo: read SelectionState (primary first)
    W-->>D: ctx (Entities = [e])
    D->>R: OfferSet(ctx)
    loop each descriptor
        R->>R: AppliesTo(ctx) : ctx.Entities is [.] (and brain signal for Mission)
    end
    R-->>D: [Components, Mission]
    D->>CV: Draw(ctx, id)
    Note over CV: adapter feeds ctx.Entities<br/>to EntityInspectorPanel / MissionPanel
```

### ⚠ Limits — **stated, not discovered later**

| ⚠ | |
|---|---|
| **the draw is unrailed** | `R-21`/`R-62` — ⛔ nothing asserts a toggle appears on screen |
| **`L0.2` is the risk** | three hosts, three current refusals; the *"same set ⇒ same context"* rule must be **measured per host** |
| **`InspectorWindow` is 697 lines / 4 arms** | ⛔ the one `L3` task that is not a mirror-pattern slice |
| **entity selection is `NoScenario`** | ⛔ it does not survive a scenario reload — consistent with `94g`, and correct |
| ⭐⭐ **`L6.3`'s offer half cannot be railed on the PRODUCTION root** *(measured `2026-08-22`)* | 📐 `_fdpRepoAdapter` — the `IInspectableSession` Components renders through — is built at `EditorSubsystem.cs:1579`, **inside `if (!_headless)` (:1565)** ⇒ a headless editor never has one, and correctly never offers Components. ⭐ The gate therefore SPLITS: the REAL root proves REGISTRATION *(`R-67`)*, and the production descriptor factory over a stubbed session proves the PREDICATE. ⛔ Neither half alone is the gate |
| ⭐ **two Details windows on one perspective would share the borrowed `EntityInspectorPanel`'s search filter** | ⚠ `R-120` is not breached *(the shared state lives at the root and is handed in)*, but it is a real limit. ⛔ Cannot occur today — Scenario hosts one `DetailsWindow` |
| ⚠ **the brain signal calls `GetAvailableBehaviors` from a per-frame predicate** | ⭐ Same order of cost as today: `MissionPanel.DrawContent` already calls it every frame. ⛔ If the service ever becomes expensive, the signal is the one place to memoise |

---

## 7. ⭐⭐⭐ THE ONE SHELL — **target state** *(user ruling, `2026-08-22`, after the BTree visual check)*

> ✅ **APPROVED by the user, `2026-08-22`** — *"good design approved."*
> ⭐ **`build-state: READY-TO-BUILD`.** 📄 Dispatched as
> `TASKS_One_Shell_BP399.md` — ⛔ that file is a task list only; the
> design and its UML stay here.

> 🔒 **User, verbatim:** *"we have one Details window in Scenario/HSM/Btree/Blueprint perspectives and it
> is able to run multiple views and switch them and allow poping a floting window pinning/unpinned to
> current context. **This is what i call a shell and this needs to be same/reused across the
> perspectives, no parallel implementations.**"*
>
> 🔒 **And, for BTree specifically:** *"the 'Inspector' window there shows the selected-node details —
> and **this is exactly what should be the default view shown in the Details window for BTree**. The
> 'Blackboard Variables' view would be the other view selectable via Details window toolbar."*

⭐ **Confirmed by the same visual check:** the float and pin buttons **work**. `L4` is live.

### 7.1 ⛔⛔ AS-IS — **"the Details window" is TWO classes**

📐 Measured `2026-08-22`:

| perspective | window id | class | view registry | toolbar switch | float / pin |
|---|---|---|---|---|---|
| **Scenario** | `scenario_details` | ⭐ `DetailsWindow` | ✅ | ✅ | ✅ |
| **BTree** | `ai_details_btree` | ⭐ `DetailsWindow` | ✅ | ✅ | ✅ |
| **HSM** | `ai_details_hsm` | ⭐ `DetailsWindow` | ✅ | ✅ | ✅ |
| ⛔⛔ **Blueprint** | `ai_details_blueprint` | ⛔ **`BlueprintDetailsWindow`** — a separate `sealed class : ManagedWindow` | ⛔ **none** | ⛔ **none** | ⛔ **none** |

⭐⭐ **The mechanism, named so it is fixable rather than mysterious:** `PerspectiveWorkspaceRegistrar`
builds `Details = new DetailsWindow(…)` **inside `if (effectiveHost != null)`**, and
`HostKindOf("Blueprint")` returns **`null`** *(it answers only `BTree` and `Hsm`)*. ⇒ ⛔ the registrar
never builds a shell for Blueprint, and `EditorSubsystem` constructs `BlueprintDetailsWindow` instead —
**same id, same title, fewer capabilities.**

⚠ **Why it looks fine until you try something:** both are titled *"Details"* and dock in the same slot.
The difference only appears when a designer wants a second view, the toolbar, a float or a pin — none of
which Blueprint has.

### 7.2 ⛔ AS-IS — **BTree's Details shows Blackboard Variables permanently, and that is a RANK+PREDICATE fact**

| view | rank | predicate | ⇒ observed |
|---|---:|---|---|
| `details.blackboard` | **5** | `HasAsset` — *any* open document | ⭐ applies **always** ⇒ what the user sees |
| `details.variables` | **10** | outline focus ∧ `section.HasContent` | ⚠ applies **rarely** |
| ⛔ **node properties** | — | — | ⛔⛔ **does not exist as a view** — the content is stranded in `InspectorWindow`'s facet arm |

⇒ ⭐ The panel is not broken: **it is showing the only thing that ever claims it.**

### 7.3 ⭐⭐⭐ TARGET — **one shell class, per-perspective catalogues**

| ⭐ rule | |
|---|---|
| **①** | ⭐⭐⭐ **`DetailsWindow` is THE shell on all four perspectives.** ⛔ `BlueprintDetailsWindow` **dissolves** — its arms become views *(§4 already said so: "both arms become views; the registry does its arbitration generically")* |
| **②** | ⭐⭐ **A perspective differs only by its CATALOGUE**, never by its window class — 📌 `R-116`: the predicate ships with the view |
| **③** | ⭐⭐ **`HostKindOf` stops gating the shell.** ⚠ It answers *"which blackboard host is this?"* — a fair question that has **nothing to do with whether a perspective deserves a Details panel.** ⛔ Reusing it as the shell gate is the actual bug |
| **④** | ⛔ **The persisted id `ai_details_blueprint` is KEPT** — 📌 §5: a bare key rename *"silently resets layouts"*. ⭐ The TYPE changes, the KEY does not *(the same rule `L2.1` followed)* |

#### ⭐⭐ The target catalogue, per perspective — **with ranks**

| view | rank | predicate | Scenario | BTree | HSM | Blueprint |
|---|---:|---|:---:|:---:|:---:|:---:|
| `details.blackboard` | 5 | `HasAsset` | — | ✅ | ✅ | ✅ |
| `details.variables` | 10 | outline focus ∧ content | ✅ | ✅ | ✅ | ✅ |
| ⭐⭐⭐ **`details.nodeproperties`** *(NEW)* | **20** | **exactly one node selected** | — | ✅ | ✅ | ✅ |
| `details.components` | 30 | exactly one entity | ✅ | — | — | — |
| `details.mission` | 40 | one entity ∧ brain | ✅ | — | — | — |
| `details.runtime.*` | 50 | `Mode != Planning` ∧ kind | — | ✅ | ✅ | ✅ |
| `details.graphsignature` | *(as built)* | Blueprint ∧ ≥1 editable graph | — | — | — | ✅ |

⭐⭐⭐ **Rank 20 is what delivers the user's ask:** with a node selected on BTree, node properties
**outranks** Blackboard (5) and Variables (10) ⇒ it becomes the **default**, and Blackboard Variables
becomes the other toolbar entry. ⛔ Deselect the node and its predicate declines ⇒ Blackboard returns.

⚠ **One rank interaction, stated rather than buried:** `details.runtime.*` is **50**, so while a session
is LIVE the Runtime view still outranks node properties. ⭐ That is deliberate — you started a run to
watch it — and 📌 `R-98` means one toolbar click switches, remembered per context. ⭐⭐ **Approved by the
user, `2026-08-22`:** *"runtime having higher rank during live session is OK."*

#### ⛔⛔ AS-BUILT (`S1`, `2026-08-22`) — **the node predicate carries a SECOND clause**

📐 **The catalogue row above says `details.nodeproperties` applies on *"exactly one node selected"*.
⚠ As built it is `exactly one node selected ∧ the designer is NOT working in the variable outline`**
*(`DetailsViewPredicates.ExactlyOneNodeNotInTheOutline<T>`)*.

| | |
|---|---|
| 🔴 **Why the one-line version is not enough** | node properties is **Rank 20**, Variables is **10** ⇒ with only the *"one node"* clause a node selected on the canvas would **outrank the variables list while the designer is clicking rows in the outline** |
| ⭐ **What it preserves** | `Q32` ruling 2 — *"selection routes"* — the outline→Details routing built across batches 79–87. 📐 The retired `BlueprintDetailsWindow.ShowingVariables` encoded the SAME rule as `focus != GraphCanvas`; this is that rule stated from the node view's side |
| ⭐ **Where it lives** | **one** helper in `DetailsViewPredicates` *(`R-13`)*, used by `S1`'s Blueprint view and by `S2`'s BTree/HSM view — ⛔ not copied into two descriptors |
| ⚠ **What it does NOT read** | whether the outline has rows. That half is the Variables view's own `section.HasContent`; if both decline, `R-117`'s grey line is what the designer gets |

### 7.4 ⭐⭐ THE TARGET CLASS DIAGRAM

```mermaid
classDiagram
    direction LR

    class DetailsWindow {
        <<the ONE shell>>
        +Frame() DetailsFrame
        +OpenFloat(WindowManager) DetailsViewWindow
        +Pin(WindowManager) DetailsViewWindow
        +ShowsFloatAndPin bool
        +SetPropertiesForm(Func) void
        +HasPropertiesForm bool
    }
    class BlueprintDetailsContribution {
        <<S1 - composition root, one call>>
        +InstallInto(registrar, windows, asset, drawers, refactor)$ void
    }
    class DetailsViewRegistry {
        +OfferSet(DetailsContext)
        +Default(DetailsContext)
    }
    class IDetailsViewInstance {
        <<interface>>
        +Draw(DetailsContext, string) void
    }

    class NodePropertiesDetailsView {
        <<NEW - from InspectorWindow>>
    }
    class BlueprintNodeDetailsView {
        <<NEW - from BlueprintDetailsWindow>>
    }
    class UtilityDetailsView {
        <<NEW - from InspectorWindow>>
    }
    class VariablesDetailsView
    class BlackboardDetailsView
    class RuntimeDetailsView

    class InspectorWindow {
        <<RETIRED by L5>>
    }
    class BlueprintDetailsWindow {
        <<RETIRED by L5>>
    }

    DetailsWindow o-- DetailsViewRegistry
    DetailsViewRegistry o-- "0..*" IDetailsViewInstance

    IDetailsViewInstance <|.. NodePropertiesDetailsView
    IDetailsViewInstance <|.. BlueprintNodeDetailsView
    IDetailsViewInstance <|.. UtilityDetailsView
    IDetailsViewInstance <|.. VariablesDetailsView
    IDetailsViewInstance <|.. BlackboardDetailsView
    IDetailsViewInstance <|.. RuntimeDetailsView

    InspectorWindow ..> NodePropertiesDetailsView : content EXTRACTED to
    InspectorWindow ..> UtilityDetailsView : content EXTRACTED to
    BlueprintDetailsWindow ..> BlueprintNodeDetailsView : content EXTRACTED to

    BlueprintDetailsContribution ..> DetailsViewRegistry : adds node view
    BlueprintDetailsContribution ..> DetailsWindow : installs Properties form

    NodePropertiesDetailsView o-- NodePropertiesSource
    PerspectiveWorkspaceRegistrar *-- NodePropertiesSource
```

#### ⛔ AS-BUILT (`S2`, `2026-08-22`) — **`NodePropertiesSource`, and why the view is not enough**

| | |
|---|---|
| ⭐⭐ **the box** | `Shell/NodePropertiesSource` — the facet dispatcher, the StructEdit edit service, its custom drawers, the `ExpressionTargetField` accessor, **and the one facet cache** |
| ⭐ **why not on the view** | 📌 `R-120`: a view instance is per-**WINDOW** *(docked · float · pin)*, but these services are per-**PERSPECTIVE** and the composition root re-wires them when the document changes. ⛔ On the instance, one document switch would have to reach N windows |
| ⭐⭐⭐ **why the CACHE is there too** | the **predicate** asks *"can I map this selection to a facet?"* and the **draw** asks the same question ⇒ ⛔ two caches would be two answers *(ruling 9)*, and the failure is a view that claims the panel and renders nothing — `R-117` one floor down |
| ⚠ **what stays per-instance** | both StructEdit **sessions** — §1: *"an uncommitted edit buffer … the view instance, legitimately"*. ⚠ **Stated `L4` consequence:** a docked panel and a float of this view hold two sessions over one facet and the last dirty frame wins. ⭐ Same class of limit `VariablesDetailsView` records; ⛔ not introduced here and not solved here |
| ⭐ **how a re-wire reaches the instances** | a `Generation` counter the view compares — 📌 `R-126`'s pull: the retired window dropped its session *inside* `SetFacetEditService`, and there is no such call to hook when N instances exist |

⛔⛔ **AND TWO ARMS MOVED, NOT ONE** *(`BP-431`)* — §7.6 ② named only the **facet** arm. 📐 Measured: the
**default-value (`B-3`)** arm read the *same* `_currentFacet` field, so extracting one alone would force a
second facet cache. ⭐ Batch 74's own record settles that it belongs here: *"the surface earns itself: it
is **NODE-scoped** (you see the default of the variable this node writes) where Track C's table is
**ASSET-scoped**."* ⇒ **it IS node properties.**

⛔⛔ **AND WHO REGISTERS IT — measured the hard way** *(`BP-433`)*. §7.4 draws **two classes under one
id**; ⚠ registering the generic one for every perspective **collided with Blueprint's own** and
`DetailsViewRegistry.Add` **threw at startup** *(Batch 81's guard, first live catch)*.

| perspective | node view | registered by |
|---|---|---|
| **BTree · HSM** | `NodePropertiesDetailsView` *(facet-based)* | ⭐ the **registrar**, gated on `effectiveHost != null` |
| **Blueprint** | `BlueprintNodeDetailsView` *(drawer-based)* | ⭐ `BlueprintDetailsContribution`, at the root |

⭐⭐ **That gate is NOT §7.3 ③'s mistake repeated.** ③ objects to `HostKindOf` gating **the SHELL** —
*"which blackboard host is this?"* has nothing to do with deserving a Details panel. ⛔ It has
**everything** to do with whether a perspective's nodes are described by **facets**: the facet dispatcher
is a BTree/HSM concept, and Blueprint's nodes are drawn by `IBlueprintNodeDrawer`.

⛔⛔ **`InspectorWindow` NO LONGER EXISTS** *(`S5`, `2026-08-22`)* — ⚠ *(was: "still exists — its
parameter-sync arm (`S4`) and utility stub (`S3`) stay")*. ⭐ All six arms are Details views or
asset-row menu items; after `S4` it drew nothing at all. 📄 §7.6 ④⑤.
⭐⭐ **Its asset header and collision strip are GONE as of `S2b`** — see §7.4a; ⛔ the sentence that stood
here *("`S5` cannot delete it until the header and the strip have a home")* is **SUPERSEDED**: they have
homes, and ⛔ **neither home is a Details view.** ⭐ **Its utility stub is gone as of `S3`** — §7.4b.

⛔⛔ **AND `S5` IS BLOCKED ON `S4`, NOT ON `S3` — correcting a claim I made in the `S2b` report**
*(`BP-439`)*. 📐 Measured after `S3`: `InspectorWindow` is **301 lines with exactly ONE arm left** —
`PARAMETER SYNCHRONIZATION`. ⇒ ⭐ deleting the window deletes that arm, and §7.6 ④ **defers it by design**
*(`R-99`, after the orchestrator wiring)*. ⚠ §7.7's own row already said it: *"Only **parameter sync** is
genuinely sequenced."* ⇒ ⛔ **the `S2b` report's *"`S5` blocked on `S3` alone"* was wrong**, and §7.6's
④-before-⑤ order was right all along.

#### 7.4a ⭐⭐⭐ AS-BUILT (`S2b`, `2026-08-22`, `BP-434`–`BP-437`) — **the asset-scoped arms are NOT Details views**

🔒 **User ruling, `2026-08-22`, verbatim:** *"go to definition and rename and find references, these all
sound like context menu items of a blueprint graph node and not anything to put to a details panel
view."* … *"oh i see, asset related context menu items then, still nothing for a details panel view."*
… *"if collision strip is a warning about naming collision or something, it need to be routed to where
the collision can be seen or fixed."* … *"picker should not have that menu."*

⛔⛔ **`BP-431` assumed these arms needed a HOME IN THE SHELL, and that premise was wrong.** ⭐ A gesture
that acts on **the asset you are pointing at** belongs on the thing you point at; a **warning** belongs
in the window that lists warnings. ⇒ ⭐⭐ **the routing, not the relocation, is the design content:**

| arm | ⭐ where it went | why there |
|---|---|---|
| ⑥ **collision strip** | ⭐⭐ **`DiagnosticsWindow`**, as `AIE053` rows at **`Info`** severity *(`SubElementCollisionDiagnostics`)* | 📄 `docs/designs/blueprint-integ-1/DESIGN.md` §5.7: *"surface `SubElementCollision` diagnostics … **in the shared windows**"* — ⭐ this is that document's own home, not a new idea |
| ① **Find References · Rename…** | ⭐⭐ **the Asset Browser's row context menu**, opt-in per host via `AssetBrowserPanelOptions.RowCommands` | 📄 `AI_Editor_Shared_Infrastructure.md` §16.1: Find References is *"Used by **the right-click menu**, the Find Results window, and indirectly by the rename preview"* |
| ① **Go to Definition** | ⛔ **DELETED** | 📐 the Inspector's was an **empty placeholder body**; the real one is `CommandCatalog.GoToDefinition` on the graph *(`BP-76`)* ⇒ ⭐ ruling 9: there was never a second implementation to preserve |

⛔⛔ **THE STRIP WAS DEAD, and that is the load-bearing finding — not the move** *(`BP-435`)*. 📐 Measured:
`DrawCollisionDiagnosticStrip` called `SubElementCollisionDetector.GetBindingAmbiguities`, which returns
`Array.Empty` **unconditionally** *(by its own doc — surfacing it as a runtime error would be a false
positive)*. ⇒ ⚠ **the red strip could never draw, on any input, since it was written.** ⭐ The new rows
use `GetCollisions`, which the same doc invites, at **`Info`** — ⛔ bindings resolve by full FQN, so a
shared short name is never ambiguous at runtime, and an `Error` would be exactly the false positive the
detector refuses.

⭐⭐⭐ **ONE panel, TWO hosts, and the default is the SAFE one** *(`BP-436`)*. 📐 `AssetBrowserPanel` is the
**single** implementation *(in-degree 10)*, hosted by `AssetBrowserDockedWindow` **and**
`AssetPickerModal`. ⇒ ⛔ a menu added to the panel would appear in **both**, and *"Rename…"* mid-pick is
a different job wearing the same widget. ⭐ **`RowCommands` defaults to EMPTY**, so the picker is correct
**by omission** rather than by someone remembering to opt out — ⚠ the silent-default shape pointed the
safe way round, and railed on the **constructed** modal *(`R-67`)*.

⚠ **`AssetRenameModal` is EXTRACTED, not rewritten** *(§7.4's `..>`)*, and it keeps §16.2's split: OK
computes a **PREVIEW** into the Find Results window; ⛔ it never calls `ApplyRename`. ⭐ Drawn as a
**frame overlay** *(`BP-327`, fourth occurrence guarded)*.

#### ⛔ AS-BUILT (`S1`, `2026-08-22`) — **two boxes the design did not have, and why**

| box | why it exists |
|---|---|
| ⭐⭐ **`BlueprintDetailsContribution`** | 📐 **A reference-wall fact.** `VariablePropertiesModal` and `BlueprintNodeDrawerRegistry` live in `Hrot.Blueprints.Editor`, **above** `Hrot.Editor.AiShared` where the shell and the registrar live ⇒ the registrar cannot build either. ⭐ Same shape as `L6.3`/`L6.4`'s Scenario adapters. ⛔ **ONE call at the root, not three loose lines** — the node view, the Properties form and its frame overlay ship together, so a rail on the constructed editor covers all three |
| ⭐⭐ **`DetailsWindow.SetPropertiesForm` / `HasPropertiesForm`** | 📌 `R-109`: Properties is a CUSTOM form, so the shell cannot own one across the wall. ⭐ A delegate — the same shape as `W4`'s `ResolveStagedField` and `L6.5`'s brain signal. ⚠ **`HasPropertiesForm` REPLACES a type test**: `window is IVariablePropertiesFormHost` separated the perspectives only while Blueprint had its own window class; with one shell it answers `true` everywhere and says nothing |

⚠ **Two other as-built differences, named:**
① **The Properties form is a FRAME OVERLAY**, not a `DrawClientArea` line — 📌 `ManagedWindow.Render`
returns early when the window is closed or belongs to another perspective, so a modal drawn there
vanishes with the panel *(`BP-327`'s own lesson)*. ⇒ ⚠ it leaves
`EveryModalAWindowOwnsIsDrawnTests`'s scope *(that rail only sees modals held in a window FIELD)*; the
frame rail covers it instead, and now reddens if the installer never registers the overlay.
② **The asset is PULLED, not pushed** — `BlueprintDetailsWindow.Retarget(bpAsset)` is gone; the view
reads a `Func<BlueprintAsset?>` on the frame it needs it *(`R-126`)*, and detects a document switch by
comparing the asset rather than by being told. ⭐ The ASSIGNMENT still happens where `Retarget` was
called, so the timing is unchanged.

⛔⛔ **`..>` says EXTRACTED, not WRAPPED — and that is §6 `L3`'s *"do not delegate this one"*.**
⚠ `L3`'s default strategy IS delegation *(a thin view borrowing the existing surface, as
`RuntimeDetailsView` does)*; ⭐ the node rows are the exception because wrapping would leave both
697-line and 350-line windows standing as the implementation, which is the duplication this section
exists to end.

#### 7.4b ⭐⭐ AS-BUILT (`S3`, `2026-08-22`, `BP-438`) — **a stub that is honest, and DORMANT rather than dead**

📐 **The enumeration, before the port** *(`search_graph(name_pattern=".*UtilityConsideration.*")` ⇒ 7 nodes,
plus a repo-wide grep)*: `UtilityConsiderationSelection` has **exactly TWO** C# sites — its own record
declaration and the `if` in `InspectorWindow`. ⇒ ⛔⛔ **nothing in this repo RAISES it**, so the arm had
**never drawn**. 📐 A second query — `.*Utility.*` under `Hrot/` — returns **zero** nodes: there is no
utility-AI editor surface here at all.

⭐⭐⭐ **Which is exactly why it is PORTED and not DELETED** — 📌 the `2026-08-15` rule *("unreferenced is
not unintentional")*, and the design record claims it in three places:

| where | what it says |
|---|---|
| `docs/designs/utility-ai/Utility_AI_Design_v1_1.md` | a **LIVE** architecture document for the whole layer |
| `.dev/_DONE/utility-ai/Utility_AI_Editor_Wireframes.md` | specifies the **two-pane option × consideration host** this arm belongs to |
| `.dev/_DONE/utility-ai/batches/BATCH-14-INSTRUCTIONS.md` §1d | *"Add `UtilityConsiderationSelection` + inspector dispatch arm"* — ⭐ the arm was added **deliberately**, ahead of its producer |

⇒ ⭐ **DORMANT** *(a designed capability whose producer is unbuilt)*, not **DEAD** — 📌 the two-property
distinction: it overwrites nothing and harms nothing.

| ⭐ decision | why |
|---|---|
| ⭐⭐ **registered UNGATED** | its predicate is the SELECTION's existence, which is a **sharper** statement than any host-kind gate ⇒ a gate would be a second, weaker copy of the same rule. ⚠ No `R-117` risk: it never claims the panel while nothing raises the selection |
| ⭐⭐⭐ **it SAYS it is not built, and names the design** | ⛔ the retired arm drew a heading + an index pair and stopped, which reads as *"loading"*. ⚠ It also cited **`P5-02`**, a phase id that **does not exist** in the utility-AI record *(the corpus's only `P5-02` hits belong to `group-maneuvers`)* |
| ⭐ **Rank 20, same as node properties** | a consideration IS the selected element. ⚠ **Never a tie** — `details.nodeproperties` also needs its perspective's facet dispatcher to map the selection, and a consideration is not a graph node |
| ⭐ **the load-bearing rail is REGISTRATION, not behaviour** | ⛔ every behavioural rail on this view describes a case production cannot reach today ⇒ the assertion that matters is *"the REAL editor registers it"* — otherwise the port is a class nobody constructs *(`BP-327`'s shape)* |

### 7.5 ⭐ THE SEQUENCE — **selecting a BTree node**

```mermaid
sequenceDiagram
    autonumber
    actor U as Designer
    participant C as BTree canvas
    participant S as EditorSelectionStore
    participant D as DetailsWindow (BTree)
    participant R as DetailsViewRegistry
    participant NP as NodePropertiesDetailsView

    U->>C: click a node
    C->>S: ActiveSubSelections = [BTreeNodeSelection]
    D->>D: Frame() builds the context
    D->>R: OfferSet(ctx)
    R-->>D: [blackboard r5, nodeproperties r20]
    Note over D: no remembered pick for this shape<br/>=> Default() takes the highest rank
    D->>NP: Draw(ctx, idScope)
    NP-->>U: the node's properties
    U->>D: toolbar - Blackboard Variables
    D->>D: Pick(ctx, "details.blackboard") remembered per context key
```

### 7.6 ⭐ THE ORDER — **`BP-399` re-staged against this target**

| # | item | why here |
|---|---|---|
| **①** | ✅ **BUILT `2026-08-22` (`BP-428`)** — ⭐⭐⭐ **Blueprint gets the real shell**; `Details` no longer gated on `HostKindOf`, the id is kept, `BlueprintDetailsWindow` **deleted**, its node arm now `BlueprintNodeDetailsView` at `details.nodeproperties`/**Rank 20** | ⛔ **first**: until Blueprint has the shell, "node properties" has two homes and the extraction target is ambiguous. ⚠ **Atomic by necessity** — the old window claims `ai_details_blueprint` and `RegisterCore` throws on a duplicate |
| **②** | ✅ **BUILT `2026-08-22` (`BP-432`)** — ⭐⭐ **`details.nodeproperties` on BTree + HSM**, `Shell/NodePropertiesDetailsView` + `Shell/NodePropertiesSource`, registered by the registrar for every perspective | ⭐ one view id, three perspectives; ⚠ the two sources reconciled as ① promised. ⛔⛔ **TWO of `InspectorWindow`'s arms moved, not one** — see the as-built note below |
| **②b** | ✅ **BUILT `2026-08-22` (`BP-434`–`BP-437`)** — ⭐⭐⭐ **the asset-scoped arms leave `InspectorWindow`, and NONE of them becomes a Details view**: collision strip → **Diagnostics**, Rename…/Find References → **the Asset Browser row menu**, Go to Definition → **deleted**. 📄 **§7.4a** carries the routing and the user's ruling | ⛔⛔ **Not in `BP-399`'s original five rows, and it had to be:** `BP-431` measured that `S5` would strand them. ⭐ Doing it here is what **unblocks ⑤** |
| **③** | ✅ **BUILT `2026-08-22` (`BP-438`)** — ⭐ **`details.utility`**, `Shell/UtilityConsiderationDetailsView`, registered UNGATED on every AI perspective | ⭐ ported as the stub it is, and it now **SAYS SO** — ⛔⛔ **it was also UNREACHABLE**, see §7.4b |
| **④** | ✅ **BUILT `2026-08-22` (`BP-448`)** — ⭐ **`details.parametersync`** at **Rank 15**, `Shell/ParameterSyncDetailsView` + `ParameterSyncSource` | ⚠⚠ **CORRECTED `2026-08-22` — see the note below.** ⛔ This cell read *"the bindings reach the runtime"*; 📐 **re-measured, no binding the panel can AUTHOR is emittable yet** |
| **⑤** | ✅ **BUILT `2026-08-22` (`BP-449`, `BP-450`)** — ⭐⭐ **`InspectorWindow` is DELETED**, and `ai_inspector_*` is out of `layout/default/imgui.ini` **and** `fdp_windows.json` | ⭐ After ④ the window drew **nothing**, so retiring it was the completion, not an extra. ⚠ **`BP-450`: I first claimed the layout half was a no-op and was WRONG** — the stale-layout rail caught it |

#### 7.6a ⛔⛔ AS-BUILT CORRECTION (`2026-08-22`) — **what `S4`'s panel can and cannot do**

⚠⚠ **④ above overstated `R-99`'s satisfaction, and the overstatement was MINE.** ⭐ The claim was
*"`Q49` + `Q50` made the bindings reach the runtime."* 📐 **Re-measured against the corpus rather than
against a test fixture:**

| measured | |
|---|---|
| the panel offers `subAsset.BlackboardVariables` and refuses without them | `ParameterSyncSource.ModelFor:219` |
| corpus split — **managed ⟺ has variables** | **15** managed *(all with variables)* · **11** not *(all without)*, no mixed case |
| ⇒ ⭐ **the panel can only author against a Category-2 callee** | its params live in the root params occurrence slot, bounded by the largest tier's payload via the compile-time analyzer (`DESIGN_Occurrence_Scoped_Storage.md` §30.11/§30.15) |
| ⛔ the master's params budget is the largest tier's payload | ⇒ **the generator skips every such asset** with a `BTREE0002` |

⇒ 🔴 **the authorable set and the emittable set are DISJOINT today.** ⭐ 📄 The full measurement, the three
candidate routes and the user's decision to postpone live in
**[`Architect_Question_50`](Architect_Question_50_The_Master_Blackboard_Declares_The_Subtree_Slice.md)**
*("THE LIMIT — re-measured")* — ⛔ not restated here.

⭐⭐ **What ④ still gets right, and why it is NOT withdrawn** *(📌 the mirror error — measure what the diff
BUILT before pulling it)*: the panel is **not** the inert surface `R-99` warned about. It reads a real
asset, writes real persisted bindings through `IBTreeSyncableAsset`, and **says which of four refusals
fired** instead of collapsing them. ⛔ **What it cannot do is make the generator emit** — ⭐ and that is a
generator-side design call, **not a defect of this view.**

⚠ **`S5` is unaffected**: `InspectorWindow`'s arm had the *same* reach, and strictly less of it.

⚠ **Not in this list, deliberately:** the **Diagnostics** and **Layout/byte-budget · Asset settings** rows.
📐 `BlackboardAuthoringWindow` already contributes `details.blackboard`; ⇒ ⭐ **measure whether those rows
are already satisfied before building anything**, rather than adding views that duplicate it.

✅ **MEASURED `2026-08-22` (`S0`) — BOTH ARE ALREADY SATISFIED, and no code is owed.** 📐 `BlackboardDetailsView`'s
own header records that §6 `L3`'s **three** rows ship as **ONE** view: `BlackboardAuthoringWindow.DrawClientArea`
is a single flowing body with **no seam** to split, and `VariablesPanelControl`'s host **IS** that window
*(`:509`)*. ⇒ ⛔ adding views for those rows would duplicate `details.blackboard`, which is what this note
existed to prevent.

### 7.7 ⚠ WHAT THIS SECTION SUPERSEDES

| prior text | status |
|---|---|
| §4's row *"`BlueprintDetailsWindow` … ⚠ both arms become views"* | ⭐ **still true** — §7.3 ① makes it a dated, ordered commitment rather than an aside |
| §6 `L3`'s *"Node properties"* row | ⭐ **superseded by §7.6 ②** — the row named two sources and no order; §7.6 gives both |
| §7.4's *"`S5` cannot delete it until the header and the strip have a home (`BP-431`)"* | ⛔⛔ **SUPERSEDED by §7.4a.** ⭐ They have homes as of `S2b` — ⛔ and the premise underneath it *("a home" meant "a Details view")* was **wrong**: the user routed all three OUT of the panel. ⇒ ⭐ `S5` is blocked on `S3` alone |
| `BP-427`'s claim that *"the design gates two of `BP-399`'s five rows"* | ⛔⛔ **WRONG, corrected here.** *"Do not delegate this one"* is a **strategy** constraint *(extract, don't wrap)*, ⛔ not a blocker. Only **parameter sync** is genuinely sequenced |

---

## 8. ⭐⭐⭐ `BP-515` — **tabs or stacked headers, and a request for a view** — DESIGN + AS-BUILT `2026-10-22` (ui)

🔒 User, `2026-09-17`: *"there is a detail panel on each host, 'chameleon style' switching the views (via radiobuttons now, **should have
been tabs** …)"* · `2026-10-06` (the spec, tracker `BP-515`): *two modes chosen by a small icon button — **tabbed** (one tab per view) or
**stacked** (every view in its own collapsing header). An event that asks for a view selects its tab, or expands its header AND scrolls it
into view. **Float** and **pin** stay as icon buttons: right-aligned on each header (… allow-overlap), right-aligned in the tab bar in tabbed
mode* · `2026-10-22`: *"when i select 'Properties…' from context on an entity, it should open the 'Details' panel (which already contains the
entity component view), not the entity inspector panel."* · `2026-10-22`, on the first build: *"Properties activation feom menu is a
global ui action, as any other manu actoon shoukd be, no direct calls please"* (`R-1024`).

**INVENTORY** (`2026-10-22`; a read-only corpus + code sweep): the switch is ONE draw (`DetailsWindow.DrawToolbar`, radio buttons
`DetailsWindow.cs:563-578`, float / pin `:585-591`); ⛔ no request / event asks the shell for a view (searched `ShowDetails`,
`DetailsRequest`, `RequestView`, `FocusView`, `OpenDetailsFor` — none); the entity components view is `ScenarioComponentsViewDescriptor`
(`details.components`, Rank 30, `ScenarioComponentsView.cs:128-191`), registered on the **Editor's Scenario** shell only
(`EditorSubsystem.cs:3441-3467`) — CGF / SimHost / IG have no Scenario Details; "Properties…" is registered by the map pack
(`MapInteractionPack.cs:437`) and reaches the inspector through `InspectorMapLink`. FontAwesome 6's whole private-use range is baked into the
UI face (`IconsFontAwesome6.IconMin…IconMax`) — any glyph is an icon once named.

| the build rests on | code — how it is | design basis |
|---|---|---|
| a pick for a view NOT in the offer set is dropped, and the key ignores the entities | ✅ `DetailsViewSelector.Resolve` `:84-92`, `KeyOf` `:129-136` | §2 "the toolbar's remembered pick" |
| the map pack cannot see `DetailsWindow` (AiShared references Presentation, never the reverse) | ✅ `Hrot.Editor.AiShared.csproj:37`; ⚠ §1's "they do not reference each other" is stale | §1 |
| the action registry throws on a second `Register` | ✅ `GlobalActionRegistry.cs:21-27` | CE-1150 ② — *"Properties… registered by whoever has the window manager"* |
| the Editor builds its map (`Initialize`) BEFORE its windows (`RegisterWindows`) | ✅ `EditorSubsystem.cs:2044` in `Initialize`, `:3441`/`:3776` in `RegisterWindows` | — |
| the entity inspector is KEPT, not retired | ✅ no code retires it | ✅ `Q47-E` *"no retiring yet"* (`Architect_Question_47_The_Entity_Context.md:137-141`) |

```mermaid
classDiagram
    direction LR
    class DetailsWindow { <<existing, grows>> + Layout: DetailsLayout · + RequestView(viewId) · + OpenFloat(wm, d) · + Pin(wm, d) · instances: 0..N }
    class DetailsLayout { <<NEW enum>> Tabs · Stacked }
    class DetailsViewSelector { <<existing>> Resolve · Pick · ClearPick }
    class DetailsWindowPanelViewModel { <<existing, grows>> + Layout }
    class ShowEntityPropertiesEvent { <<NEW event 8066>> Target }
    class WindowManager { <<existing, grows>> + FrameStarted every frame }
    class MapInteractionPack { <<existing>> Properties: publish select + ShowEntityPropertiesEvent }
    class DiagnosticsWindowsBundle { <<existing, grows>> AnswerProperties - the inspector shows itself }
    class EditorSubsystem { <<existing, grows>> ScenarioDetails.Answer(event, details.components) }
    class IconsFontAwesome6 { <<existing, grows>> Thumbtack · UpRightFromSquare · TableColumns · LayerGroup }
    DetailsWindow --> DetailsLayout
    DetailsWindow o-- DetailsViewSelector
    DetailsWindow ..> DetailsWindowPanelViewModel
    DetailsWindow ..> IconsFontAwesome6
    MapInteractionPack ..> ShowEntityPropertiesEvent : publishes
    DetailsWindow ..> WindowManager : answers on FrameStarted
    DiagnosticsWindowsBundle ..> WindowManager : answers on FrameStarted
    EditorSubsystem ..> DetailsWindow : Answer(...)
```

```mermaid
sequenceDiagram
    participant U as the user
    participant A as Properties handler - every map host
    participant B as the map interaction bus
    participant M as WindowManager
    participant D as scenario_details - Editor
    U->>A: Properties… on an entity
    A->>A: SelectionChangeRequest on the world bus
    A->>B: publish ShowEntityPropertiesEvent - no window is called
    M->>D: FrameStarted - every frame, open or closed
    D->>B: is a request there?
    D->>M: yes - FocusWindow(itself)
    D->>D: RequestView(details.components) - pending
    Note over D: next frames - the selection lands, Components joins the offer
    D->>U: Tabs - its tab selected · Stacked - its header open and scrolled into view
```

```mermaid
graph TD
    P[MapInteractionPack.Build - every map host] -->|Properties publishes| E[ShowEntityPropertiesEvent on the map bus]
    E -->|Editor - answers| SD[scenario_details - Components view]
    E -->|CGF / SimHost / IG - answers| I[entity inspector - DiagnosticsWindowsBundle]
    ED[Editor's inspector] -.->|AnswersProperties false| E
    style ED stroke-dasharray: 4 4
```

*What the pictures show that prose hid: the action calls NO window — it publishes a request, like every other map menu action
(`OpenLayerControl`, `ToggleMap3D`, `ToggleShoulderView`), and the window that answers it drains the request on a per-frame hook, because a
CLOSED window is never rendered and would otherwise never hear it; the shell's view request then WAITS — the selection lands a frame later.
On the Editor two windows could answer, so its inspector is told not to (`AnswersProperties: false`).*

| decision | rule |
|---|---|
| **DS-1 two layouts** | `DetailsLayout { Tabs, Stacked }` on the shell, **Tabs** by default; one glyph button switches (it shows the OTHER layout's glyph, with a tooltip); remembered per window for the session — ⏳ saving it with the layout is a follow-up |
| **DS-2 tabs** | one tab per offered view in `Rank` order, drawn even for a single view (the bar carries the buttons); the selected tab IS `Choice.View` (R-98 unchanged); a click is `Pick`; ImGui is told `SetSelected` whenever the choice changed from outside (a `Rank` fallback, a request) |
| **DS-3 stacked** | every offered view in its own collapsing header, `Rank` order; on first sight only the chosen view's header is open; ImGui keeps each header's open state; OPENING a header is `Pick` (so the tabs show it next) |
| **DS-4 instances** | one per DRAWN view — tabs: one, switching disposes as before; stacked: one per open header; a view no longer offered is disposed; an empty offer still disposes nothing (unchanged). §2's `0..1` becomes `0..N` in stacked mode |
| **DS-5 float / pin** | glyph buttons — tabs: trailing in the tab bar, acting on the selected tab; stacked: right-aligned on EACH header (`SetNextItemAllowOverlap`), acting on THAT header's view. `OpenFloat` / `Pin` gain a descriptor overload |
| **DS-6 the request** | `RequestView(viewId)` is PENDING until the view is offered (at most `RequestFrames` = 120 frames), then `Pick` + reveal: tabs select it, stacked opens its header and scrolls it into view. ⭐ A method on the window the host already holds — ⏳ a bus event only once a caller cannot reach the window |
| **DS-7 Properties… opens THIS panel, on every ECS host** ⭐ *(R-1024, amended `2026-10-22`)* | ⭐ the Properties… handler is registered by the composition that builds the shell — `EntityDetailsBundle`, on every ECS host ([canvas-context-menu-design §12](../designs/gizmos-1/canvas-context-menu-design.md) HA-3 / HA-4): the selection request, `WindowManager.FocusWindow(detailsId)`, `RequestView("details.components")`. ⛔ The shell knows nothing of actions or menus. ⛔ SUPERSEDED twice the same day: ① the Editor REPLACED the pack's handler with one calling the window (`GlobalActionRegistry.Replace`) — 🔒 *"no direct calls"*; ② a `ShowEntityPropertiesEvent` the window ANSWERED on `WindowManager.FrameStarted` (the inspector on CGF / SimHost / IG) — 🔒 *"Windows themselves should not answer … the global action handler should open the detail panel"* · *"the details panel … should show it on every ECS host"* |
| **DS-8 the model** | `DetailsWindowPanelViewModel` gains `Layout` — an additive dump field, a deliberate change, ⛔ not a regenerated golden; `ChosenViewId` / `OfferedViewIds` / `ShowsViewSwitch` keep their meaning |

**Rejected — one line each:** *a second static link like `InspectorMapLink`* — CE-1150 is deleting that pattern; *`Pick` straight from the
handler* — the selector drops it before the selection lands; *a "show view" bus event now* — its only caller holds the window; *stacked as the
default* — today's users see one view at a time, tabs are the closest affordance.

**As-built `2026-10-22`** — matches the diagrams, with one measured deviation: ⚠ **ImGui's "trailing" tab buttons sit right after the
last tab, not at the bar's right edge** ⇒ the tabbed layout draws its layout / float / pin glyph buttons as an overlay right-aligned on the
tab bar's row (many wide tabs could run under them — four views fit). ⚠ **ImGui.NET's managed `BeginTabItem` with flags takes a `p_open`,
which adds a close button** ⇒ the shell calls `igBeginTabItem` with a null `p_open`. `GetContentRegionMax` is gone in this ImGui ⇒ the right
edge is the cursor plus the available width. `DetailsWindow`: `DetailsLayout`, `Layout`, `RequestView` / `PendingViewRequest` /
`RevealViewId` / `FrameForDraw`, `InstantiatedViewIds`, `OpenFloat(wm, d)` / `Pin(wm, d)`, `DrawTabs` / `DrawStacked` (the radio buttons
are gone), `Answer(requested, viewId)`; `WindowManager.FrameStarted`; `ShowEntityPropertiesEvent` (8066); the pack's Properties handler
publishes it; `DiagnosticsWindowsBundle.AnswerProperties` + `DiagnosticsHostServices.AnswersProperties`; `InspectorMapLink`'s window list
and `ShowWindowFor` deleted (the map lookup stays for CE-1150); glyphs `Thumbtack`, `UpRightFromSquare`, `TableColumns`. ⛔ The first build's
`GlobalActionRegistry.Replace` / `EditorSubsystem.PropertiesToDetails` are removed (R-1024). Rails: `TheDetailsPanelHonoursARequestForAViewTests` ×4 (the request waits
then picks and reveals · expires · the dump's `layout` · pin / float a given view) and the frame rail
`TheDetailsPanelDrawsTabsAndStackedHeadersTests` (real ImGui frames: tabs, a request switching the tab, stacked with two headers open, back
to tabs with one instance) — ✅ red-proved (the request ignored · the stacked reveal ignored); `Hrot.Editor.Tests`
`MapEntityMenuHandlerTests.BP515_Properties_IsARequest_AndTheInspectorAnswersIt` (the action opens nothing; the event carries the entity;
the inspector shows itself on the next frame) and `TheDetailsPanelHonoursARequestForAViewTests.BP515_TheShell_AnswersARequest…`.
The existing Details suites stay green unchanged (`DetailsWindowDumpsItsChoiceTests`, `TheFloatAndPinEntryPointsAreReachableTests`,
`TheOneShellIsOnEveryPerspectiveTests`, …). ⚠ Not yet seen on the Windows GL.

| tabbed (the layout glyph right-aligned on the bar) | stacked (both headers open after a request) |
|---|---|
| ![](../assets/details/details-tabs.png) | ![](../assets/details/details-stacked.png) |

## 9. ⭐⭐ `CE-1247` — **the Summary view: IG's "Entity Properties" card, on every host** — DESIGN + AS-BUILT `2026-10-22` (ui)

🔒 User, `2026-10-22`: *"CE-1247: agreed, convert to summary card"* — on the lean *"fold it into the Details panel as a small 'Summary'
view every host gets, and retire the IG window."*

**INVENTORY** (`search_graph` `.*(Summary|EntityInspector|EntityCard).*` Class → 40, and `.*ViewDescriptor$` → 16): no entity-summary
view exists; the IG's `Hrot.IG.UI.EntityInspectorPanel` + `EntityInspectorState` (one host, one window `ig_entity_properties`) is the only
summary; the map's `EntityCards` (`Fdp.Diagnostics.Contracts`) is a *draw* API, not a model — ⛔ not reusable as a view. Entity views on the
shell today: Components 30 (every host, CE-1150), Mission 40 / AI 45 / Runtime 50 (Editor Scenario only).

| the build rests on | code — how it is | design basis |
|---|---|---|
| the IG card shows id, TKB type, position, affiliation, damage | ✅ `EntityInspectorPanel.DrawContent` | ✅ tracker `CE-1247` |
| each value has a source on EVERY host | ✅ `NetworkIdentity`, `TkbIdentity`, `SimTransform`, `EntityInfo.ForceId`, `Health` — `ResolvedStyle` is DERIVED from `EntityInfo` + `Health` + IG overrides (`StyleResolutionSystem.cs:113-176`) and only IG / Editor run it | ✅ the user's *"no precalculated percentages"* (`2026-09-05`, quoted at `StyleResolutionSystem.cs:165`) |
| the IG's selection is the panel's selection | ✅ both read `SelectionState` from the World (`IgApplication.GetSelectedEntity`, `WorldEntitySelectionSource.Selected`) | ✅ `UX_Feature_Selection.md` §2.7.4, ruling ① *one selection per host* |
| every ECS host composes the shell | ✅ `EntityDetailsBundle` on Editor, CGF, SimHost, IG, RB, Stride | ✅ §8 / `canvas-context-menu-design.md` §12 |
| the default view is the highest rank that applies | ✅ `DetailsViewRegistry` `OrderByDescending(Rank)` | ✅ §3 |
| the IG's standalone draw path is unreached | ✅ `IgSubsystem.RegisterWindows` always calls `SetPanelsWindowManaged` (the one production `new IgApplication`) | ⛔ searched, none |

```mermaid
classDiagram
    class EntityDetailsBundle { +Workspace +Window }
    class DetailsViewDescriptor { Id Title Rank AppliesTo Create }
    class EntitySummaryViewDescriptor { <<new>> ViewId = details.summary  Rank = 35  For(world) }
    class EntitySummaryView { <<new>> Draw(ctx, scope) }
    class EntitySummary { <<new>> Read(view, entity)  Name NetworkId TkbType Position Side ShownAs Health }
    class ScenarioComponentsViewDescriptor { details.components  Rank 30 }
    class IgEntityPropertiesWindow { <<deleted>> }
    class EntityInspectorState { <<deleted>> }
    EntityDetailsBundle --> EntitySummaryViewDescriptor : registers
    EntityDetailsBundle --> ScenarioComponentsViewDescriptor : registers
    EntitySummaryViewDescriptor ..> DetailsViewDescriptor : builds
    EntitySummaryView --> EntitySummary : reads the World through
    IgEntityPropertiesWindow --> EntityInspectorState
```
*What the picture shows that prose hid:* the card is ONE more descriptor on the bundle every host already composes — no host learns of it,
and the IG pair is deleted rather than re-hosted.

```mermaid
sequenceDiagram
    participant Sel as SelectionState (World)
    participant DW as DetailsWindow (any host)
    participant V as EntitySummaryView
    participant S as EntitySummary
    Sel->>DW: one entity selected (WorldEntitySelectionSource)
    DW->>DW: offered = Summary 35, Components 30 (+ Editor's 40/45/50)
    DW->>V: Draw(ctx) — highest rank, or the remembered pick
    V->>S: Read(world, entity)
    S-->>V: rows present only for components the entity has
    V->>V: publish the panel model, draw the rows
```

| ⭐ the rule | |
|---|---|
| ⭐⭐ **Rank 35** — above Components, below the Editor's Mission / AI / Runtime | on IG / CGF / SimHost / RB the card is what a selection shows (the IG operator's view, kept); on the Editor's Scenario a brain-equipped entity still opens on its AI views. ⚠ An Editor entity with no brain now opens on Summary, not Components — one tab away; Properties… still asks for Components (§8) |
| ⭐⭐ **read the SOURCES, not `ResolvedStyle`** | the card works where no style runs; where `ResolvedStyle` exists and its affiliation differs (an IG symbol override, *Force Hostile*), a **Shown as** row says so — the IG's information is kept, not lost |
| ⭐ **a row per component the entity HAS** | ⛔ no zero-filled lines for absent data (the IG card showed `0` for a missing TKB type) |

Rejected: **keep the IG window** — a second summary surface on one host, and the user approved the fold · **put the card inside
`EntityInspectorPanel`** — that is the Components view's body; a header there would show on every Components draw and not stand as its own
tab · **read `ResolvedStyle` for side / damage** — blank on SimHost / CGF / RB, which never run `StyleResolutionSystem`.

**AS-BUILT** — `Hrot.Editor.AiShared/Shell/EntitySummaryView.cs` (`EntitySummary`, `EntitySummaryView`, `EntitySummaryViewDescriptor`,
`EntitySummaryViewPanelViewModel`), registered in `EntityDetailsBundle`'s constructor. Deleted: `IgEntityPropertiesWindow`,
`Hrot.IG.UI.EntityInspectorPanel`, `EntityInspectorState` (+ its tests, re-homed onto `EntitySummary`), the IG standalone draw of it, the
`ig_entity_properties` golden id and the `ig-entity-properties` cluster-only kind.

## ⛔ HISTORY — **how the answer was reached. ⛔ Not the design; do not quote it.**

### 📐 INVENTORY — **what was enumerated before any of this was decided** *(`R-74`, `2026-08-20`)*

```
search_graph(".*(RuntimeInspector|InspectorWindow|InspectorPane|DetailsWindow|DetailsPanel|
  VariablesWindow|VariablesPanel|BlackboardAuthoring|LiveBlackboard|WatchWindow|WatchPanel|
  GraphSignature|BreakpointsWindow).*", label="Class")                              → 52
search_graph(".*(TkbDescriptorRegistry|TkbEntityTypes|MissionPanel).*")             → 62
grep "Count != 1|Count == 0"  {Blueprint,BTree,Hsm}SelectionBridgeHelper.cs         → 3 of 3
grep -rn "IsVolatile" (excl Tests)                                                  → 6
grep "new EditorSelectionStore(" / "CreateRegistrar("  EditorSubsystem.cs           → 3 / 3
```

⭐ **Already built and reused:** the focus latch · the registrar's claim chain · the volatile-window pin
mechanism *(precedent `ComponentEditWindow`)* · the mode axis · per-asset selection memory.

### ⛔ Three leans of mine the user overturned

| my lean | ⭐ what was ruled instead |
|---|---|
| *"unify the three `Count != 1` refusals"* | ⛔ **`R-118`: delete them.** A bridge reports; a predicate decides availability. ⚠ `null` meant *"nothing"* **and** *"more than one"* **and** *"unresolvable"* — three facts flattened into one |
| *"`Instanceable: false` ⇒ re-host, and the shell shows *shown in its own window*"* | ⛔ **`R-120`: a view owns no shared state**, so nothing needs arbitrating. ⭐ `R-110`'s warning was about a symptom |
| *"give Scenario the lighter registrar"* | ⛔ **`R-121`: same mechanism, different contents.** ⚠ the lighter one kept the asymmetry and renamed it |

### ⭐ And one guess of the user's that measurement confirmed outright

*"likely the entity selection is a property of the entity itself, stored in ECS repo which is global"* —
📐 **`SelectionState { IsSelected, IsPrimarySelection }` already exists**, globally registered, written by
`SelectionInteractionSystem` *(click · box-select · `ClearAllSelections`)*, read by three renderers, and
it **already carries the primary**. ⇒ `EntityInspectorPanel`'s `HashSet` and `SharedEntitySelection` are
two later copies. ⚠ **`R-105` is upheld in intent, superseded in mechanism** — a cell shared by four
stores is still an editor-side copy; the World is what all four were trying to agree about.

### ⭐ Closed questions

| | |
|---|---|
| `Q-i` Scenario's registrar | ✅ `R-121` |
| `Q-ii` publish a multi-selection before a view consumes it | ✅ **approved** — the grey line makes it safe; the alternative is a context that lies |
| `Q-iii` `RuntimeInspectorWindow` | ✅ **approved: dissolve** — routed, then removed *(`R-13`)* |
| `Q-iv` two instances of an editing view | ✅ dissolved by `R-120` |


## ⭐⭐ As-built `2026-12-29` — **a view that publishes NOTHING is indistinguishable from one that does not apply** *(CE-18105)*

📌 Found walking tutorial T89. With an aircraft genuinely selected (`GET /selection` → `primary 1003`; the panel's own `entityCount` 1), the five views offered reported: ⭐ `details.form.unit` **26 fields** · `details.brain` **2** · `details.orders` **2** — ⛔ **`details.homerunway` NULL** · ⛔ `details.components` **NULL**.

⇒ ⛔⛔ **`details.homerunway` is where an aircraft's return-to-base is authored**, so a reader could neither see the aircraft's home nor tell *"this unit has none"* from *"this view published nothing"*.

✅ **BUILT:** `HomeRunwayDetailsView` publishes every frame it draws — **including when it does not apply** (`applies: false`) — carrying the closed pick's `preview`, `isSet`, `open`, the pick's rect, and, while open, **each row with its own rectangle and `chosen`**.
⭐⭐ **The row rects matter beyond this view:** they are how a walk picks a `FieldKind.Choice` value **without driving the ImGui popup** — the general recipe now recorded on `CE-18109`, and applied a second time to the tool strips (`CE-18110`).
⚠ **Still NULL and unfixed:** `details.components`, and the other views counted in `CE-18105`.
