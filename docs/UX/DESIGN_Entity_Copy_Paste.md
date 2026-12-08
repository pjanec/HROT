<!--STATUS
state: LIVE
updated: 2026-11-07
build-state: BUILT
current-answer: §2 (the one path) and §3 (placement)
stale-below: nothing
known-rot: none
related-designs:
  - docs/UX/DESIGN_Scenario_Lifecycle_Review.md — owns the finding LC-3 (no copy / paste) and the user rulings; this doc is its build design
  - docs/DESIGN_Scenario_Macros.md — owns the macro expander (§15) whose core this design SHARES (one slice expansion for macros and paste)
  - docs/UX/DESIGN_Map_Interaction.md — owns the placement gesture (§4 D16, PlacementSession) paste reuses
  - docs/DESIGN_Entity_Authoring_Surface.md — owns the one creation tail (R-145) every paste request goes through
  - docs/UX/DESIGN_Edit_Mode_Undo.md — a paste in Edit is one undo step (Edits.Submit brackets it)
  - docs/blueprints/DESIGN_Entity_Reference.md — owns how references are stored (EntityRef = network id, EntityLink = + how it was written)
-->

# Copy, Paste, Duplicate — one path, shared with macro expansion *(A5 / LC-3, ui, `2026-11-07`)*

🔒 **User, verbatim:** *"copying entity can be pretty easily done by saving just that entity into a scenario JSON and then reconstructing"* ·
*"why having two different ways?"* · *"please investigate a multi-select copy with the references … They cannot be just placed at the very same
place as the originals."* · *"Mouse wheel is reserved for map zoom … the same gesture as for placing the entities. … first click places and then
we can drag, which rotates."* · *"Cool if we can refactor to reuse the same code path in both. That's the best outcome."*

## 0. INVENTORY

| query | result |
|---|---|
| grep `CloneEntity\|DuplicateEntit\|CopyEntity\|EntityClipboard` (C#) | **0** — nothing copies an entity |
| graph `search_graph .*Macro.* Class` | stale index (no `SelectionMacro`): grep used — `MacroExpander`, `MacroExpansionSystem`, `MacroInsertion`, `MacroBirth`, `SelectionMacro`, `MacroPreviewGizmo` / `MacroGhostDraw` |
| `IScenarioEntityExtractor` implementations | **1** — `StagingEntityExtractor` (CGF); callers: `ScenarioLoadStep:198/202`, `CgfEpisodeLoadHandler:124`, `MacroExpander:120` |
| `INetworkIdAllocator` implementations | `DdsIdAllocator` (cluster blocks), `BlockIdManager`, `SequentialIdAllocator`, `PlayerSequentialIdAllocator` |

## 1. What exists, measured

| piece | where | what it does for us |
|---|---|---|
| write a selection | `ScenarioSerializer.Serialize(repo, header, onlyGuids)` (`ScenarioSerializer.cs:167`) | the slice; an outside reference is written as that entity's key |
| slice → requests | `StagingEntityExtractor.Extract(…, ids, remapper, ExtractionPasses)` | network ids PRE-ALLOCATED (pass 1, `:285-298`); references inside the slice remapped to them (`BuildRefScope`, `:301`) before anything exists |
| move every position | `Relocation : LeafApplier` (`EntityRefRemap.cs:656`) | transforms, waypoints, areas inside params, turned by a heading — the extractor's `AfterResolve` pass |
| the expander's per-child step | `MacroExpander.Flatten` (`MacroExpander.cs:87-160`) | strip the slice's `EntityGuid`, derive a fresh one, build the `EntityCreationRequest` |
| the one creation tail | `Edits.Submit(EditOp.Create)` → `EntityCreation.RequestEntityCreation` (`ScenarioSpawnAdapter.cs:477-508`, R-145) | Edit and Live alike; journalled; refused in Review; one undo step in Edit |
| the placement gesture | `PlacementSession` (CE-4309) | press = where, drag = heading, release = create |
| the ghosts | `MacroGhostDraw.Draw` | the macro preview's drawing |

⚠ **The gap, measured:** the extractor's reference scope holds ONLY the slice's entities — a reference to one OUTSIDE (a copied squad's
commander) resolves to nothing. The expander resolves outside references for its PARAMETERS only (`ScenarioParams.Prepare(…, outside)`).
⇒ the shared step gains an OUTSIDE scope that the extractor falls back to. ⛔ Macros do NOT pass one (as built): a macro reaches the world outside ONLY through its args (SR-58), so a file reference to it stays refused — the scope is an OPTION of the shared step, Paste passes the live world (`LiveRefScope`).

## 2. The one path

### 2.1 Classes

```mermaid
classDiagram
  direction LR
  class SliceExpander {
    <<NEW, Hrot.Common.Macros — the shared core>>
    Expand(sliceJson, from, to, toHeading, options, ids, outside) Requests
  }
  class SliceOptions {
    <<NEW record>>
    GuidRoot : Guid
    GuidPrefix : string
    Transient : bool
    Owner : int
    PerChild : hook(comps, localGuid, childGuid, request)
    BeforeResolve : LeafApplier
  }
  class MacroExpander { <<existing — now calls SliceExpander>> Expand(instance …) }
  class EntityClipboard {
    <<NEW, Hrot.Presentation.Edits>>
    Copy(world, selection) bool
    Paste(world, at, heading) int
    Ghosts() offsets
  }
  class StagingEntityExtractor { <<existing>> Extract(…, passes) }
  class ExtractionPasses { <<existing record>> BeforeResolve · AfterResolve · + Outside }
  class Relocation { <<existing>> }
  class ScenarioSerializer { <<existing>> Serialize(onlyGuids) }
  class PasteGizmo { <<NEW>> drives PlacementSession, draws MacroGhostDraw }
  class PlacementSession { <<existing, V-5>> }
  class Edits { <<existing>> Submit(Create) }
  MacroExpander ..> SliceExpander : file → slice
  EntityClipboard ..> SliceExpander : memory → slice
  EntityClipboard ..> ScenarioSerializer : Copy
  SliceExpander ..> StagingEntityExtractor
  SliceExpander ..> Relocation : AfterResolve
  StagingEntityExtractor ..> ExtractionPasses
  PasteGizmo ..> PlacementSession
  PasteGizmo ..> EntityClipboard : Paste on release
  EntityClipboard ..> Edits : one Create per entity
```
*What the picture shows that prose hid: macros and paste meet in ONE class — the extract, the relocation, the fresh ids and the request are
written once; each entry point only says where the slice comes from and what differs (transient or saved, a macro origin or none).*

### 2.2 Paste, end to end

```mermaid
sequenceDiagram
  participant U as the author
  participant G as PasteGizmo + PlacementSession
  participant C as EntityClipboard
  participant S as SliceExpander
  participant X as StagingEntityExtractor
  participant E as Edits.Submit → RequestEntityCreation
  participant O as the owning node (the editor in Edit, CGF in Live)
  U->>C: Copy (Ctrl+C) — Serialize(onlyGuids) → slice + its anchor (the primary)
  U->>G: Paste (Ctrl+V) / Duplicate (Ctrl+D) — arms, ghosts follow the cursor
  U->>G: press (where) · drag (turn) · release
  G->>C: Paste(at, heading)
  C->>S: Expand(slice, from = anchor, to = at, heading, options: saved, "copy:" + paste id)
  S->>X: Extract — ids pre-allocated, inside refs remapped, outside refs from the live world, Relocation
  X-->>S: requests
  S-->>C: requests with fresh EntityGuids (derived), new mission task ids
  loop each request
    C->>E: Submit(Create) — one undo step for the whole paste in Edit
    E->>O: EntityCreationRequest
  end
```
*What it shows: the slice is expanded where the author is (the scenario load does the same — ids come from the cluster's allocator, so another
node accepts them), and every entity is created through the one creation tail, so Edit and Live do not differ.*

### 2.3 Modules — who calls what, each frame

```mermaid
graph TD
  MP[MapInteractionPack<br/>registers the PasteGizmo tool] --> GZ[PasteGizmo<br/>per frame: ghosts, placement]
  GZ -->|on release| CB[EntityClipboard]
  CB --> SE[SliceExpander]
  ME[MacroExpansionSystem<br/>per frame on the instance owner] --> MX[MacroExpander] --> SE
  SE --> XT[StagingEntityExtractor]
  CB --> ED[Edits.Submit → EntityCreation]
  ACT[Copy / Paste / Duplicate actions<br/>EntityDetailsBundle, every map host] --> CB
```
*What it shows: nothing new runs per frame except the paste tool while armed; the expansion runs once, on release.*

### 2.4 Rules

| | rule |
|---|---|
| saved, not transient | a pasted entity is an ordinary scenario entity (a macro child is transient, SR-169) |
| fresh identity | `EntityGuid` derived from the paste's id + the copied entity's GUID (`EntityGuidDerivation`, as macro children); mission task ids new (`MissionPlanIds.Renew`, the one routine `OrdersPlanEdits.CopyAsNew` uses) |
| references | inside the slice → the copies (pre-allocated ids); outside → the existing entity (the live world's scope) |
| modes | Edit and Live; not Preview (thrown away on Stop); refused in Review by the gate |
| ⭐ every reference field, by construction *(CE-4856, as-built `2026-12-08`)* | the rebase / resolve / remap passes are `LeafApplier`s over the ONE type-driven walker (`EntityRefRemap`), so a paste remaps every `EntityRef` / `EntityLink` / `AreaLink` the walker's plan reaches — and the plan now enters members declared as a read-only collection interface (`IReadOnlyList<T>`, `IEnumerable<T>` …), not only arrays and `List<T>`. ⛔ Before, `RoutePlan.Waypoints[].HoldUnit` (an `IReadOnlyList<RouteWaypoint>` of an immutable record) was never visited — and `ScenarioEntityWalk` skipped the route's leaves after relocating its positions — so a pasted route kept the SOURCE scenario's squad GUID and an air-transport route never finished its Pickup hold. A read-only list is rewritten as a COPY and stored back (never written in place). Rails: `EntityRefWalkerSweepTests` (every registered component's reference fields, found by an independent reflection, must be in the plan — a new field shape the walker skips fails there), `EntityRefTests.CE4856_*`, `EntityClipboardTests.CE4856_*` (incl. the real `ua-air-rescue` pasted whole) |
| ⭐ a turn turns the content's plain-float headings and vertex offsets *(CE-4855, as-built `2026-12-08`)* | the same `Relocation` that turns `SimTransform` rotations turns two more shapes found BY TYPE-PLAN, no per-component code: a `float` marked `[HeadingDegrees(Anticlockwise)]` (`TerrainFeature.HeadingDeg`, `TerrainBlock.HeadingDeg`, `SpawnArea.FacingDeg` — all count anticlockwise, so by **minus** the compass turn, wrapped to [0, 360); a 315° turn takes 0 to 45) and a `Vector2` list marked `[RelativeOffsets]` (`EditablePolyline.Points`, which the overlay adds to the entity's position in WORLD axes without turning them — `LiveOverlay.cs:209`, `OverlayCompiler.PolylineOf` — so they must turn about the entity). Macro placement shares it (`SliceExpander`). ⛔ Left unmarked: relative or runtime angles (engagement-arc bearings, radar / air-combat bearings, yaw drift, `WeatherField` sun / moon azimuth — a global, not a placement). A new world-frame float heading is a `Bearing`, or carries the attribute. Rails: `S0WalkerTests.CE4855_*`, `EntityClipboardTests.CE4855_*` (real `fl-timber-house`), `MacroExpanderTests.CE4855_*`, the sweep's marked-member test |
| no `MacroInstance` | paste leaves only the units (a macro instance leaves its marker) |

## 3. Placement *(user, `2026-11-07`)*

| | |
|---|---|
| the gesture | the entity placement's own (`PlacementSession`): PRESS places the anchor (the primary selected entity), DRAG turns the group about it with the ghosts shown, RELEASE creates; a plain click keeps the group's heading |
| ⛔ no wheel | the wheel zooms the map while placing |
| Esc | cancels |
| *Paste here* (map menu) | the anchor is the clicked point, at once |

## 4. Stages

| | |
|---|---|
| ✅ as built `2026-11-07` | **C1** `SliceExpander` (`Hrot.Common/Macros`) carries the extract + relocate + derived GUID + request build; `MacroExpander.Flatten` calls it (its origin, parameter binding and nested flattening as the per-child hook); `ScenarioRefScope.Fallback` + `ExtractionPasses.Outside`. **C2** `EntityClipboard` (`Hrot.Common/Macros` — it needs nothing above `Hrot.Common`) over `MacroExpander.Slices` with `MacroExpansionSystem.IdAllocator`; a command link is carried as the load's own `InitialUnitSubordinateIntent` (an `EntityLink` by GUID), so a copied subordinate's commander lands on the copied HQ's PRE-ALLOCATED id, and a subordinate copied alone keeps the ORIGINAL commander (measured: 2 vs 9001); `ActiveMissionPlan.WithNewTaskIds()` (a new record, CE-4046). Rails: `EntityClipboardTests` 4/4 + the 38 macro rails unchanged |
| ✅ as built `2026-11-07` | **C3** actions *Copy* / *Paste* / *Duplicate* (549–551, Edit group, Edit + Live, units and graphics, `Ctrl+C` / `Ctrl+V` / `Ctrl+D`) — `CopyPasteActions`, built by the map pack beside Add Entity (`EntityAuthoring.CopyPaste`, one clipboard per map, every authoring host); Copy takes the selection when the clicked entity is in it, else the clicked one (the anchor = the clicked one). The paste tool is `PasteGizmo` (`ScenarioSpawnAdapter.ArmPaste`): the ONE `PlacementSession` (+ `Pending` — the pure query the draw and the release share) over the copy's ghosts (`MacroPreview.FromRequests`, the macro preview's own routine; `MacroGhostDraw` turned by the drag); one paste per arming. The map's menu shortcuts read `"Ctrl+X"` (a modified press matches only it) — one key mechanism. ⭐ Hot path, measured: the shared ghost drawing allocated every frame (a boxed `foreach`, a per-frame interpolated line) and **every `FixedString32` / `64` / `128` built anywhere allocated 48 B** (`Encoding.UTF8.GetEncoder()` per construction — every gizmo label every frame); fixed with an index loop, cached lines and `Utf8.FromUtf16` (static) in all four fixed-string types. ⏭ not built: a paste with nothing selected by key (the map's shortcuts resolve through the selected unit's menu). ⭐ **Paste on the empty map (as built, same day):** `CanvasMenuUpdateSystem.CanPaste` (set by the map pack beside the clipboard) adds *Paste* (`PasteEntities`, Ctrl+V) to the empty map's menu once something is copied, greyed with Add Entity's own reason (the seat, a recording). ⚠ **Deviation, argued:** it ARMS the one paste tool (the ghost under the cursor, press places) instead of pasting "at the clicked point, at once" — the menu's click event (`GizmoMenuActionEvent`: anchor + action id) carries no world point, and adding one is a change to the terminal's wire contract (FDP), not this item. Rail `AddEntityActionTests.A5_TheEmptyMap_OffersPaste_OnceSomethingIsCopied_GreyedLikeAddEntity` |
| **C1** | `SliceExpander` extracted from `MacroExpander.Flatten`; `ExtractionPasses.Outside`; the macro rails stay green (`MacroExpansion*`, `MacroInsertion*`) |
| **C2** | `EntityClipboard` Copy / Paste over it; rails: one unit, a commander + subordinates (inside refs to the copies), a subordinate alone (outside ref kept), positions relocated + turned, fresh GUIDs, new task ids, not transient |
| **C3** | actions Copy / Paste / Duplicate (Edit + Live) + the paste tool (PlacementSession + ghosts) + *Paste here* |

## 5. Port — a whole saved scenario pasted into another *(unreal-ig, `2026-12-07`; build-state: BUILT)*

🔒 User, `2026-12-07`: port the demo scenarios onto Štěchovice — *"it serves both purposes, demonstration and testing"* (the features run in a real
environment, and what breaks there goes to HROT as a note).

```mermaid
sequenceDiagram
  participant A as agent
  participant R as POST /scenario/paste (DebugApiService.PasteScenario)
  participant C as EntityClipboard (exists)
  participant X as SliceExpander + Relocation (exist, §2)
  A->>A: POST /scenario/new {name, terrain: Stechovice} (opens it in Edit)
  A->>R: {scenario, anchor{position, heading}, at{position, heading}}
  R->>C: CopyScenario(file text, anchor, heading) — NEW: the saved file IS the slice
  R->>C: Paste(world, at, heading) — unchanged: one undo step, Edits.Submit per entity
  C->>X: Expand(slice, Relocation(anchor→at)) — references kept, fresh GUIDs, new task ids
  A->>A: POST /scenario/save {name}; copy the source's checks.json; POST /director/verify
```
*What the picture shows that prose hid:* the port adds ONE method (`CopyScenario`: the file text becomes the copy) and one route; everything that
moves, turns and re-keys the entities is the Paste every copy already makes — no second relocation.

| ⚠ known limits | |
|---|---|
| heights | every z moves by `at.z − anchor.z` (one offset): a flat demo (z 0) pasted on hilly ground is lifted to the ground at `at`; ground units follow the ground as they move, aircraft keep that offset |
| what is NOT moved | an untyped number in a behaviour's params (only typed points, areas, rotations and bearings are relocated — §2); the source's header text (its *What/Judge* names old coordinates) |
| the scenario's takes | camera keys are not entities — a port's takes are drafted anew from its own recording |

Rail: `EntityClipboardTests.Port_AWholeScenario_PastedMovedTurnedAndLifted_ItsReferencesKept`.
