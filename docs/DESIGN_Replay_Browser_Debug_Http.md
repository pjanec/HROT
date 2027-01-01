<!--STATUS
state: LIVE
build-state: BUILT — steps 1–4 (RB-1…RB-8) BUILT 2026-10-26, as-built in §7 (step 4 §7.4; the windowed map's boot-world binding left as CE-3328); R-4080, R-4081, R-4083 (RB-7, POST /selection reopened) ruled; RB-1…RB-6, RB-8 leans
updated: 2027-01-01 (§8 G11–G13) · 2026-10-26 (§7.4 step 4 as-built — timeline reads, POST /selection, the map headless; the shown world's bus and the selection's world fixed) · 2026-10-26 (§7.3 step 3 as-built — view, histories, export jobs) · 2026-10-26 (§7.2 step 2 as-built — the seek forms on every host, lifecycle search, /events; the lifecycle search's network-id defect fixed) · 2026-10-26 (§7 step 1 as-built — backend) · 2026-10-26 (R-4083: POST /selection reopened, RB-7) · 2026-10-26 (R-4082: built by ONE lane, backend — the ui handoff withdrawn unstarted) · 2026-10-26 (first version — coordinator, from the user's request after backend's R-3053…R-3055 left the Replay Browser with no HTTP control)
current-answer: ⭐ §8 MEASURED 2026-12-31 (an AAR session over HTTP: what works, gaps G1–G7 and how CE-3935 closed them; the runbook RUNBOOK_Replay_Analysis_Over_Http.md) · §0 rulings and leans · §1 before / now / needed · §2 the feature map · §3 UML · §4 claim table · §5 INVENTORY · §6 build · §7 as-built (where it deviates from §3)
stale-below: none
known-rot: none
known-conflict: none
related-designs:
  - docs/RUNBOOK_Replay_Analysis_Over_Http.md — OWNS the procedure: analysing a past run from its recording over HTTP, step by step
  - DESIGN_Replay_Time_Axis_And_Review.md — the Replay Browser's timeline and seek on the SIM axis (one ReplayTimeMap for the browser and the cluster)
  - DESIGN_Http_Control_Through_The_Cluster_Master.md — OWNS the route table every host answers (R-3053…R-3055); this design makes the Replay Browser answer the SAME routes and adds only what no other host has. Built by the same lane, backend (R-4082)
  - designs/replay-browser-2/DESIGN.md — OWNS the Replay Browser itself (its sandbox, federation, search, diff, export, histories) — the features this design exposes
  - DESIGN_Agent_Shared_View.md — OWNS the readers of one unit (brain, journal, view, selection) and R-1029's value review that withdrew POST /selection (RB-7)
  - DESIGN_Director_Timeline_Editor.md — OWNS the timeline index and its lanes (R-4073, R-4079) that GET /timeline/* reads
  - Predicate-Infrastructure-Capabilities.md — OWNS the condition model /replay/search and seek-to-next-change run on
-->

# The Replay Browser over the AI debug HTTP API — every feature, through the shared routes

🔒 **User, `2026-10-26`:** *"backed unified the replay control across hosts which likely broke the replay browser ai http control; we of
course still need the replay browser to be controllable via ai debug http … preferrably using the existing api as replay broser should need
just a few specific things (like seek to next change) which is not supported by usual replay in other hosts"* · *"--mode all is not meant to
include replay browser. Replay browser is always a standalone offline host. the export to json should be added as well, no replay browser
feature should be excluded from ai debug http api"*.

## 0. Rulings and leans

| # | | |
|---|---|---|
| ✅ **R-4080** | **The Replay Browser is always a standalone, offline host** — never composed with other subsystems (already enforced: `HrotRunnerConfiguration.cs:249-257`). ⇒ in its process its debug provider is the only one, so no "any node" fallback can confuse it with a cluster | user |
| ✅ **R-4081** | **Every Replay Browser feature is reachable over the AI debug HTTP API — JSON export included, none excluded — through the SAME routes other hosts answer wherever the meaning is the same; new routes only for what no other host has** | user |
| ⭐ RB-1 | **The Replay Browser fills the provider members the shared routes already read**: `Master` (an `IClusterMasterControl` over its `FederatedReplayManager`: `Transition` to `OperatingReplay` opens, to `Idle` closes, `SeekReplay` seeks; the rest refuse), `ClusterState` (Idle / OperatingReplay), `Exercises` (what it can open on disk), `ReplayDurationSeconds`, `ReplayRecordingPath` (the shown node's file), `Drive` (play / pause / step / timescale), `Extraction` (⭐ serializer-backed — it holds `_scenarioSerializer` and does not pass it today: the silent-default pattern, CE-171's reflection fallback) | a second, Replay Browser-only route family — two ways to say "seek" |
| ⭐ RB-2 | **optional fields on existing routes, resolved once for every host**: `POST /replay {path \| paths}` (a file or a node group not in the inventory — a cluster host refuses) · `POST /replay/seek {frame}`, `{frames: ±n}` (step back, rewind = `{frame: 0}`), `{next: {entity, component?}, direction}` (next / previous change), `{next: {lane}, direction}` (next event in a timeline lane), `{cause: {frame, entity}}` (the causality jump) — the forms that are LOOKUPS over the recording resolve to a time in the debug service, then the ordinary seek; so they work on a cluster replay too | per-host resolution — the cluster hosts would never get them |
| ⭐ RB-3 | **one Replay Browser-only seam for what only it has**: `IReplayBrowserControl` on the provider — `View(node \| merged)`, `History(back \| forward)` (the playback waypoints), `Export(options) → job`, `SelectionHistory(back \| forward)` | each as a field on a shared route — they have no meaning on a cluster host |
| ⭐ RB-4 | **JSON export as a job**: `POST /replay/export {window: full \| frames \| time, from, to, format: absolute \| changelog, entities?: [ids], includeEntities, includeEvents, minified, epsilon}` → `{job}`; `GET /replay/export/{job}` → state, path, bytes. It runs `IRecordingExportService.ExportToJson` off the main thread as the panel does (`LongRunning`), never on the GUI's sandbox | a synchronous route — an hour's recording blocks the request |
| ⭐ RB-5 | **the gaps in shared routes, closed for every host**: `POST /replay/search` gains the LIFECYCLE mode (`ExecuteLifecycleSearch`; today only `ExecuteSearch`) · `GET /events` reads the active provider's event history (a provider member; today only the editor's) — in the Replay Browser the recorded events at the current frame | — |
| ⭐ RB-6 | **timeline reads for every host with an index**: `GET /timeline/lanes`, `GET /timeline/events?lane=&from=&to=&entity=`, `POST /timeline/lanes {IndexedLaneDefinition}` (a user's lane — the catalogue's existing `Register`) | the agent scanning the file for what the index already holds |
| ✅ RB-7 — **R-4083** | **`POST /selection {entity}` REOPENED, on every host — through the UI's own request path** (`SelectEntityCommand` → `SelectionRequestSystem`, the click's path; ⛔ never a direct `SelectionState` write, AV-4's rejected alternative); the selection history (RB-3) rides on it. 🔒 User: *"Reopen rb 7 if the feature makes sense"*. ⭐ **Why it makes sense** (measured): the agent's OWN work needs no selection — every selection-driven panel takes an explicit id over HTTP (§2) — but POINTING THE OPERATOR at a unit does: `/entities/{id}/focus` only centres the camera (`DebugApiService.cs:1838` publishes `CenterOnEntityCommand`), while the Replay Browser's inspector, diff and seek-to-change follow the SELECTION ⇒ after *"look at 1042 at frame 4120"* its panels still show the old unit. No route answers that ⇒ it passes AV-13's value test that withdrew it | keep it withdrawn — the operator's panels could not be pointed at the unit an agent means |
| ⭐ RB-8 | **the map routes the other hosts answer, answered here too**: `GET /view`, `POST /view/follow`, `POST /entities/{id}/focus`, `GET/POST /map/layers`, `POST /entities/{id}/debug` (the map menu's pins and AI trace) | — |

## 1. Before, now, needed

| | before `a5b0a922f` | now | needed |
|---|---|---|---|
| where replay ran | a SECOND copy of the Replay Browser engine inside the editor's debug service (`/replay/load` … a private sandbox) | the cluster master on every host (R-3054); the private copy retired | ⭐ the Replay Browser itself — its provider fills the shared members (RB-1) |
| the Replay Browser app | reads only (world, entity map, gizmos) — ⛔ never controllable | the same; every control route fails there (no master, no drive, no state) | RB-1 … RB-8 |

## 2. The feature map — every Replay Browser feature → its route

| feature (panel) | route | kind |
|---|---|---|
| open a file / a node group (Timeline, Federation) | `POST /replay {path \| paths}` · `GET /exercises` | shared + field |
| close | `POST /replay/stop` | shared |
| status: frame, frames, span, nodes, view, rate | `GET /replay/status` (+ those fields) | shared + fields |
| play, pause, rate | `POST /sim/play`, `/sim/pause`, `/sim/timescale` | shared (`Drive`) |
| step forward | `POST /sim/step` | shared (`Drive`) |
| step back, rewind, slider | `POST /replay/seek {frames: -1}`, `{frame: 0}`, `{frame}` / `{atSeconds}` | shared + fields |
| back / forward (playback history) | `POST /replay/history {back \| forward}` | Replay Browser only |
| next / previous change of an entity (Diff) | `POST /replay/seek {next: {entity, component?}, direction}` | shared + field |
| the component diff (Diff) | `POST /diff/capture` → seek → `POST /diff/compare` | shared |
| causality jump (Event browser) | `POST /replay/seek {cause: {frame, entity}}` | shared + field |
| events at the frame (Event browser) | `GET /events` | shared (gap closed, RB-5) |
| search — every mode, results seek + select (Search) | `POST /replay/search {condition}` · `{lifecycle}` | shared (gap closed, RB-5) |
| inspector: entities, components | `GET /entities`, `GET /entities/{id}` | shared (serializer-backed, RB-1) |
| brain, journal, history | `GET /entities/{id}/brain`, `/journal`, `/journal/history` | shared |
| single node / merged view (Federation) | `POST /replay/view {node \| "merged"}` | Replay Browser only |
| entity selection and its back / forward | `GET /selection` · `POST /selection` (RB-7, R-4083) · `POST /selection/history {back \| forward}` | shared / Replay Browser only |
| JSON export, every option (Timeline) | `POST /replay/export {…}` · `GET /replay/export/{job}` | Replay Browser only |
| Event Timeline: lanes, events, user lanes | `GET /timeline/lanes`, `GET /timeline/events`, `POST /timeline/lanes` | shared (RB-6) |
| the map: camera, follow, centre, layers, pins / AI trace | `GET /view`, `POST /view/follow`, `POST /entities/{id}/focus`, `/map/layers`, `POST /entities/{id}/debug` | shared (RB-8) |
| what this host can do | `GET /capabilities` | shared — reports the Replay Browser's cells |

## 3. UML

```mermaid
classDiagram
  direction LR
  class ISubsystemDebugProvider { <<exists, grown>> World · EntityMap · Extraction · Drive · Master · ClusterState · Exercises · ReplayDurationSeconds · ReplayRecordingPath · +EventHistory NEW · +ReplayBrowser NEW }
  class ReplayBrowserSubsystem { <<exists>> CreateDebugProvider() — fills the members it has }
  class ReplayBrowserMasterControl { <<NEW>> Transition(OperatingReplay | Idle) · SeekReplay(ticks) · others refuse }
  class ReplayBrowserTransport { <<NEW>> ITimeTransportFacade over the manager's playback (play, pause, step, rate) }
  class IReplayBrowserControl { <<NEW>> View(node | merged) · History(back | forward) · SelectionHistory · Export(options) job }
  class IClusterMasterControl { <<exists>> }
  class ITimeTransportFacade { <<exists>> }
  class FederatedReplayManager { <<exists>> LoadGroup · SetBaseWallTicks · SeekAll · StepForwardAll }
  class PlaybackHistoryTracker { <<exists>> }
  class IRecordingExportService { <<exists>> ExportToJson(path, out, JsonExportOptions) }
  class IRecordingSearchService { <<exists>> ExecuteSearch · ExecuteLifecycleSearch }
  class RecordingTimelineSource { <<exists, ui>> }
  class DebugApiService { <<exists, grown>> SeekReplayTo resolves frame / next / cause to ticks · Export jobs · lifecycle search · timeline reads }
  class EntityStateExtractionService { <<exists>> serializer-backed }
  ReplayBrowserSubsystem --> ISubsystemDebugProvider : CreateDebugProvider
  ReplayBrowserMasterControl ..|> IClusterMasterControl
  ReplayBrowserTransport ..|> ITimeTransportFacade
  ReplayBrowserMasterControl --> FederatedReplayManager
  ReplayBrowserTransport --> FederatedReplayManager
  IReplayBrowserControl --> PlaybackHistoryTracker
  IReplayBrowserControl --> IRecordingExportService
  ISubsystemDebugProvider --> ReplayBrowserMasterControl : Master
  ISubsystemDebugProvider --> ReplayBrowserTransport : Drive
  ISubsystemDebugProvider --> IReplayBrowserControl : ReplayBrowser
  ISubsystemDebugProvider --> EntityStateExtractionService : Extraction
  DebugApiService --> ISubsystemDebugProvider
  DebugApiService --> IRecordingSearchService
  DebugApiService --> RecordingTimelineSource
```
*What the picture shows that prose hid: the Replay Browser plugs into the SAME provider seam every host fills — the routes do not know it
is there. Only `IReplayBrowserControl` is its own, and it holds just the four things no cluster host has.*

```mermaid
sequenceDiagram
  actor A as Agent (HTTP)
  participant S as DebugApiService
  participant P as Replay Browser provider
  participant Q as IRecordingSearchService
  participant M as FederatedReplayManager
  A->>S: POST /replay {paths: [node_1.fdp, node_2.fdp]}
  S->>P: Master.Transition(OperatingReplay, paths)
  P->>M: LoadGroup(paths)
  A->>S: POST /replay/seek {next: {entity: 1042, component: "Health"}, direction: +1}
  S->>Q: the first frame after now where 1042's Health changed (ReplayRecordingPath)
  Q-->>S: frame 4120 → its ticks
  S->>P: Master.SeekReplay(ticks)
  P->>M: SetBaseWallTicks + SeekAll
  A->>S: GET /entities/1042 — the shown node's world, serializer-backed
  A->>S: POST /replay/export {window: frames, from: 4000, to: 4200, entities: [1042]}
  S->>P: ReplayBrowser.Export(options) → job
  A->>S: GET /replay/export/{job} → path, bytes
```
*What it shows: a Replay Browser-specific request ("next change") is a LOOKUP followed by the ordinary seek — the same two steps a cluster
host would run — so no host needs its own seek.*

```mermaid
graph TD
  HOST["Hrot.ClusterRunner -m replaybrowser (standalone, R-4080)"] --> DAH["DebugApiHost (HROT_DEBUG_API_PORT)"]
  DAH --> DAS["DebugApiService — main-thread jobs, drained by the host each frame"]
  DAS --> DISP["PerspectiveScopedDispatcher — ONE provider: the Replay Browser's"]
  DISP --> RBP["ReplayBrowserSubsystem.CreateDebugProvider"]
  RBS["ReplayBrowserSubsystem.Update (each frame)"] --> MGR["FederatedReplayManager"]
  RBP --> MGR
  EXP["export job (LongRunning task, its own context)"] -.->|"never the GUI's sandbox"| MGR
```
*The module view: one provider, so every "any node" fallback lands on it by construction (R-4080). The export runs on its own context, as
the panel's export does.*

## 4. Claim table

| claim | code — how it IS | design — how it was MEANT |
|---|---|---|
| the shared routes read provider members the Replay Browser does not fill | ✅ `ISubsystemDebugProvider.cs:61-90`; `ReplayBrowserSubsystem.CreateDebugProvider` fills world, entity map, gizmo buffer only | ✅ HTTP-through-master §3 (one seam per host) |
| the debug service prefers the active provider and falls back to any node for cluster facts | ✅ `PerspectiveScopedDispatcher.cs:205-244` | ✅ Q54-2 · ⇒ harmless here: one provider (R-4080) |
| the Replay Browser is refused in a combined run | ✅ `HrotRunnerConfiguration.cs:249-257` | ✅ R-4080 |
| the old surface was a second engine copy in the debug service | ✅ `a5b0a922f^` `DebugApiHost.cs:1081-1157` (load, seek, step ±, status, entities, unload, brain, journal, history, selection, search over a private `ReplayBrowserContext`) | ✅ retired by R-3054 |
| the browser seeks through its manager | ✅ ui's D1 (`ReplayTimelinePanel.cs:539-543`, `FederatedReplayManager.cs:125-183`) | ✅ Timeline design §9 |
| `/replay/search` runs no lifecycle search | ✅ `DebugApiService.Brain.cs:278` calls `ExecuteSearch` only; `IRecordingSearchService.ExecuteLifecycleSearch` exists | ✅ replay-browser-2 §6.3 (both) |
| `/events` reads the editor's history only | ✅ `_editorEventHistory ?? throw NotSupportedHere("events.read")` | ⛔ searched, no design for other hosts' event history |
| dumps fall back to reflection without a provided extraction | ✅ `DebugApiService.cs:293-310` (CE-171) | ✅ CE-171 |
| export options | ✅ `JsonExportOptions.cs:9-27` (window, format, frames, times, selection, entity, entities, events, minified, epsilon) | ✅ replay-browser-2 §3 |
| the causality jump is a seek to the event's frame + 1 with the target selected | ✅ `ReplayBrowserSubsystem.ExecuteCausalityJump` | ✅ replay-browser-2 §4.7 |

## 5. INVENTORY

```
scripts/cbm.sh search_graph name_pattern=".*(DebugProvider|DebugSurface|MasterControl|ReplayRecordingPath).*" → ISubsystemDebugProvider,
   IProvidesDebugSurface, SubsystemDebugProvider; CreateDebugProvider on CGF, SimHost, IG, ExCon, Orchestrator, Traffic, Stride, ReplayBrowser
grep: IClusterMasterControl + OrchestrationBusMasterControl (the one implementation), PerspectiveScopedDispatcher (AnyNode members),
   DebugApiService.Master.cs (EnterReplay, SeekReplayTo, StopReplay, GetReplayStatus), DebugApiService.Brain.cs (SearchReplay, journal history),
   the old /replay/* routes at a5b0a922f^, ReplayBrowserSubsystem windows (ReplayTimelineWindow, EventTimelineWindow, ComponentDiffWindow,
   ReplaySearchWindow, FederationWindow) + EventBrowserPanel, EntityInspectorPanel, PlaybackHistoryTracker, EntitySelectionHistory,
   ExecuteCausalityJump, SetViewMode, JsonExportOptions, IRecordingExportService
check_index_coverage is not available through the CLI ⇒ these lists are not proof of completeness
```

## 6. Build — ONE lane, the BACKEND lane (R-4082)

🔒 **User, `2026-10-26`:** *"Ui id not building anything niw. Better if all http stuff handle by a single lane."* · *"Wait it is nit visual so lets give it to backend"* — ⭐ every step below, the map and selection routes included; handed over as HANDOFF_Coordinator_To_Backend_Replay_Browser_Http. ⛔ The ui handoff of the same work is WITHDRAWN (it was never started).


| step | builds | accepted when |
|---|---|---|
| **1** | RB-1: the provider members (master control, transport, state, exercises, duration, recording path, serializer-backed extraction) | `POST /replay {path}`, `/replay/seek {atSeconds}`, `/sim/*`, `GET /entities/{id}` drive and read a `-m replaybrowser` host; a typed component dumps as its DTO, not `FixedElementField` |
| **2** | RB-2 seek forms + RB-5 (lifecycle search, `/events`) | every row of §2 marked "shared" answers on the Replay Browser; the lookups also resolve on the editor's own replay |
| **3** | RB-3 + RB-4: view, histories, export jobs | §2's "Replay Browser only" rows answer; an export's file equals the panel's for the same options |
| **4** | RB-6 timeline reads · RB-8 map routes · RB-7 if the user reopens it | the whole §2 table answers; the MCP catalog and skill regenerated (R-1030) |

## 7. As-built *(backend, `2026-10-26`)*

### 7.1 Step 1 — RB-1, the provider members

| as built | where | why / deviation |
|---|---|---|
| the provider fills `Master`, `Drive`, `ClusterState` (Idle / OperatingReplay), `Exercises`, `ReplayDurationSeconds`, `ReplayRecordingPath`, a serializer-backed `Extraction` and the new `ReplayBrowser` seam | `ReplayBrowserSubsystem.DebugSurface.cs` (`BuildDebugProvider`) | as §3. ⭐ `Extraction` is rebuilt per world (every seek rebinds it) over the host's own `ScenarioSerializer` (CE-171) |
| `ReplayBrowserMasterControl`: `OperatingReplay` opens an exercise **found on disk** (none named ⇒ the newest, as a cluster master picks), then seeks `TargetWallTicks` after the zero; `Idle` closes; `SeekReplay` seeks; storage / checkpoint / cancel / dump refuse with a reason | same file | ⭐ the debug service now turns a master's `InvalidOperationException` into the route's error (`DebugApiService.Master.cs` `PublishTransition`, `SeekReplayTo`) — a master that acts in place can say why it refused |
| ⚠ **DEVIATION** — `POST /replay {path \| paths}` goes through `IReplayBrowserControl.Open(paths, atSeconds)`, not `Master.Transition(OperatingReplay, paths)` | `DebugApiService.OpenRecordingFiles` | ⛔ `TransitionStateIntent` is the cluster's wire intent and carries no paths (`ClusterOpIntents.cs:11-22`); adding them would put files on a message every master reads. ⭐ The route is unchanged (RB-2); a host with no `ReplayBrowser` seam refuses a path |
| the exercises on disk: `RecordingGroupInventory.Scan(stagingRoot)` — every `nodes/node-N/exercises/<id>/*.fdp` and `shared/exercises/<id>/*.fdp`, grouped by the **sidecar's** exercise id, one file per node (a local copy wins over its archived twin) | `Fdp.Toolkits/ReplayBrowser/Federation/RecordingGroupInventory.cs` | ⭐ beside `FederatedReplayManager`, whose `LoadGroup` validation it mirrors. ⛔ `StorageGatewayModule.ScanNasExercises` lists ids only (no node files) and lives in the orchestrator |
| the replay's zero = the earliest first frame across the loaded nodes; `atSeconds` / `TotalTime` = seconds after it | `ReplayZeroTicks`, `SeekToSeconds` | the cluster's C9 meaning (`DebugApiService.EnterReplay`) |
| ONE play state: the timeline panel's when there is one, else the headless host's; playback (`Update`) runs headless too | `IsPlaying` / `PlaybackRate` | ⭐ an agent drives a `--headless` Replay Browser; ⛔ before, the frame loop ran only with a window |
| ONE open path: the timeline panel's `OnLoadGroup` and `POST /replay` both call `OpenGroup`; `ReplayTimelinePanel.SetManager(null)` on close | `ReplayBrowserSubsystem.cs` | ⚠ cross-lane edit (ui's panel, one signature) |
| `GET /replay/status` gains `browser: {exerciseId, frame, frames, atSeconds, spanSeconds, primaryNode, view, playing, rate, nodes[]}` on the Replay Browser, `null` elsewhere | `IReplayBrowserControl.Status` | RB-2's status fields |
| capability `replay.browser` | `DebugCapabilities.ReplayBrowser` | measured from the seam being wired |

Rails: `ReplayBrowserSubsystemTests.RB1_*` (a recorded two-node exercise on disk, driven only through the provider: open by inventory, seek, step,
play headless to the end, rate, refuse storage, close), `RB2_*` (open by path at a moment; a mismatched group refused);
`TheClusterControlRoutesTests.RB1_*` / `RB2_*` (a cluster host refuses a path; a refusing master answers an error; the status field);
`TheDebugProvidersDoNotUnderReportTests.TheReplayBrowser_PassesTheMembersTheSharedReplayRoutesRead` (8 rows).

### 7.2 Step 2 — RB-2 the seek forms, RB-5 lifecycle search and `/events`

```mermaid
sequenceDiagram
  actor A as Agent (HTTP)
  participant H as DebugApiHost
  participant S as DebugApiService (main thread)
  participant F as EntityChangeFinder (off the main thread)
  participant P as provider (any host)
  A->>H: POST /replay/seek {next: {entity: 1042, component: "Health"}, direction: 1}
  H->>S: ResolveReplaySeek(body)
  S->>P: ReplayRecordingPath, ReplayPosition (zero, now)
  S-->>H: ChangeScan(path, frame now, 1042, Health)
  H->>F: RunChangeScan - its own reader of the file
  F-->>H: frame 3
  H->>S: SeekReplayToFrame(3)
  S->>P: Master.SeekReplay((ticks(3) - zero))
```
*What the picture shows that prose hid: the whole-file scan never runs on the main thread or in the shown world, and the seek that
follows is the ordinary one — so the form works on the editor and a cluster node exactly as on the Replay Browser.*

| as built | where | why / deviation |
|---|---|---|
| ⭐ a new provider member `ReplayPosition` (the replay's zero and now, wall ticks) — the Replay Browser's federation, a cluster node's `ReferenceReplayLoadHandler.ReplayPosition` (the master's anchor, else its first frame; the replay clock), the editor's own recorder | `ISubsystemDebugProvider`, `EcsNodeDebugProvider`, `DebugApiService.ReplayPositionOrNull` | ⚠ not in §3's class diagram: a frame becomes `atSeconds = (ticks(frame) − zero)`, and only the host knows its zero. ⭐ It is shared, not Replay Browser-only — RB-2 asks the lookups to resolve on every host |
| `{frame}`, `{frames: ±n}` (from the frame shown now), `{cause: {frame, entity}}` (frame + 1; the entity is echoed — selecting it is `POST /selection`, step 4) resolve on the main thread and seek | `DebugApiService.ReplaySeek.cs` | as RB-2 |
| `{next: {entity, component?}, direction}` — a `ChangeScan` the host runs off the main thread in a reader of its own, then the seek; `{found: false}` when nothing changes that way | `DebugApiHost` `/replay/seek` | ⭐ ONE finder, `EntityChangeFinder` (`Fdp.Toolkits/ReplayBrowser/Diff`), extracted from the Diff panel's seek-to-change, which now calls it. ⭐ The dump is a `ScenarioSerializer`'s (CE-171): the reflection fallback collapses a fixed array to its first element and would miss a change past it |
| `POST /replay/search {lifecycle: {...}}` (or a condition with `"$type":"Lifecycle"`) — each matching unit's first and last frame | `DebugApiService.SearchReplay` | RB-5 |
| 🔴 **FOUND AND FIXED** — the replay search's lifecycle `NetworkId` mode compared the target with the entity's INDEX ("simplified … for test compatibility"); the live breakpoint had the right rule (BP-512). ⭐ ONE rule now, `LifecycleIdentity.IsNetworkId`, used by both | `RecordingSearchService.MatchesLifecycleCriteria`, `DataBreakpointManager` | ⛔ two implementations of one predicate had drifted; the HTTP form would have matched the wrong unit |
| `GET /events` reads the active provider's `EventHistory` (a new provider member) when the host keeps none of its own; `bus=world` includes a replayed world's `Replay` captures | `DebugApiService._eventHistory`, `GetEvents` | RB-5 |
| 🔴 **FOUND AND FIXED** — the Replay Browser's event history did not follow the shown frame: the federation seeks and steps with the history suppressed, so after the load its Event Browser panel showed frame 0's events at every frame. ⭐ Now a step adds the frame's events, a step back rewinds, a jump starts over (`CaptureEventsAtTheNewFrame`) | `ReplayBrowserSubsystem.DebugSurface.cs` | the panel's history and `GET /events` are the one history |

Rails: `TheClusterControlRoutesTests.RB2_*` ×3 (a frame, a step back and a causality jump resolve to their moment; `next` is a scan in its own
reader, forward / backward / none; refused outside a replay), `RB5_The_replay_search_has_the_Search_panels_lifecycle_mode` (red-proved: index
rule ⇒ no span), `ReplayBrowserSubsystemTests.RB5_*` (red-proved: no capture ⇒ frame 0 only); `TheNetworkIdPredicateAnswersTests` (the
breakpoint's rule, unchanged behaviour).

### 7.3 Step 3 — RB-3 the Replay Browser's own seam, RB-4 the JSON export

| as built | where | why / deviation |
|---|---|---|
| `POST /replay/view {view: "merged" \| "<nodeId>"}` — the Federation panel's switch (`SetViewMode`, `SetLocalEntitiesProvider`) | `IReplayBrowserControl.View` | RB-3 |
| `POST /replay/history {direction}` — the playback waypoints (the Timeline's ◀ ▶); `POST /selection/history {direction}` — the units selected; `GET /replay/status`'s `browser` carries `canGoBack` / `canGoForward` for both | `History`, `SelectionHistory` | ⭐ on a HEADLESS host the playback history moves the federation too (`WireHeadlessHistories`) — a windowed host wires it with its panels. ⚠ The selection history moves nothing headless yet: no selection systems run there (step 4, RB-7) |
| `POST /replay/export {window: full \| frames \| time, from, to, format: absolute \| changelog \| incremental, entities: [networkId], entityIndex, includeEntities, includeEvents, minified, epsilon, output}` → `{job, state, path}`; `GET /replay/export/{job}` → `{state: running \| done \| failed, path, bytes, error}` | `StartExport` | RB-4 — the Timeline panel's own call (`IRecordingExportService.ExportToJson` of the shown node's recording on a `LongRunning` task, never the GUI's sandbox). ⭐ `entities` are network ids resolved in the shown node's world, whose handles are the recording's. ⚠ `format` adds `incremental`, which the panel also offers (`ExportFormatMode`) and §0 RB-4 did not list |
| every other host answers these four routes `NOT_SUPPORTED_HERE(replay.browser)` | `DebugApiService.ReplayBrowser.cs` | §0 RB-3: no meaning on a cluster host |

Rails: `ReplayBrowserSubsystemTests.RB3_*` (node / merged view; the playback history back and forward, headless), `RB4_*` (⭐ the job's file is
byte-identical to the panel's export for the same options; bad window, unknown unit, unknown job), `TheClusterControlRoutesTests.RB3_*` (a cluster host
refuses all four; a malformed direction is told so).


### 7.4 Step 4 — RB-6 the timeline reads, RB-7 `POST /selection`, RB-8 the map

| as built | where | why / deviation |
|---|---|---|
| `GET /timeline/lanes` (the lanes that apply, each with its count, error and the index's progress), `GET /timeline/events?lane=&from=&to=&entity=&limit=`, `POST /timeline/lanes {Lane, When, Payload?}` (a user's lane — the catalogue's own `Register`; the index scans it in the background) | `DebugApiService.Timeline.cs` | RB-6. ⭐ A new provider member `Timeline` (`TimelineAccess`: the source, the catalogue, the lane context) — the Replay Browser passes the index its Event Timeline panel draws (`SyncTimelineSource`, now run headless too); every other host answered `NOT_SUPPORTED_HERE(timeline.read)` — ⭐ `2026-10-26` (CE-3330): the editor and every ECS cluster node now keep a LIVE index too ([Director Timeline §2d](DESIGN_Director_Timeline_Editor.md)) |
| `POST /replay/seek {next: {lane}, direction}` — the next / previous event in a lane, a lookup in the same index | `DebugApiService.ReplaySeek.cs` | RB-2's `next`, for lanes |
| `POST /selection {entity}` on every host — a `SelectEntityCommand` on the shown world, applied by its `SelectionRequestSystem` on the next frame; refused where the world registers no selection | `DebugApiService.SelectEntity` | RB-7 (R-4083). ⛔ never a direct `SelectionState` write (AV-4) |
| the map pack's systems run on a HEADLESS Replay Browser too — it builds the pack on its first open (`BuildMapInteraction`, extracted from `Initialize`); only the mouse gesture system needs a window | `ReplayBrowserSubsystem.Update`, `OpenGroup` | ⭐ so `POST /selection`, `/selection/history`, `/entities/{id}/focus` go through the systems a click does |
| 🔴 **FOUND AND FIXED** — nothing swapped the SHOWN world's own bus: the Replay Browser swapped only the interaction bus, so everything published on the shown world (`SelectEntityCommand`, the inspector's `SelectionChangeRequest`, `CenterOnEntityCommand` from `/focus`) was never read. ⭐ Swapped once a frame before the systems, as a kernel does (`ModuleHostKernel.cs:657`) | `ReplayBrowserSubsystem.Update` | ⚠ safe: the playback injects the recorded events into the context's separate `SandboxBus` |
| 🔴 **FOUND AND FIXED** — the pack's selection view was bound to the world it was BUILT over (`MapInteractionPack.cs:260`); on the Replay Browser that is the boot world (windowed) or the first opened one (headless), while the shown world switches per node / merged view. ⭐ `EcsSelectionState(Func<EntityRepository>)` + `MapInteractionContext.SelectionWorld`; the Replay Browser passes `() => _activeRepo` | `EcsSelectionState.cs`, `MapInteractionContext.cs`, `MapInteractionPack.cs` | ⚠ cross-lane (ui's files), additive: every other host passes nothing and keeps its fixed world. ✅ **CE-3328 fixed (ui, `2026-10-26`):** the gesture system (`SelectionInteractionSystem`) takes the same provider (`MapInteractionPack` passes `ctx.SelectionWorld`), so a click on a loaded recording resolves in the shown world and asks its request system; the order / RTS / authoring pieces stay on the boot world and hide in a recording by the world's `ReplayState` (DAR F7). ⛔ Was: built over the boot world — a click resolved its pick there |
| 🔴 **FOUND LIVE AND FIXED** — `-m replaybrowser` with no `-n` asked a cluster master for a node id (C1, R-4009) and waited forever: the offline host never opened its debug API | `Hrot.ClusterRunner/Program.cs` (the C1 exemptions) | ⭐ the Replay Browser joins orchestrator / all / editor as a launch that never asks — R-4080: it is a standalone offline host |
| 🔴 **FOUND LIVE AND FIXED** — on a HEADLESS host without the editor nothing drained the cluster debug API's main-thread jobs: `orchestrator.Run()` loops the updates, only the windowed loop drained the queue. ⇒ every main-thread route (`/status` included) hung on `-m replaybrowser --headless`, `-m cgf --headless`, … since the API was added (`3d5743a84`) | `SubsystemOrchestrator.Run(beforeFrame)`, `Program.cs` | ⭐ the headless loop runs the same frame boundary (drain, then clear the panel captures) before each update |
| 🔴 **FOUND LIVE AND FIXED** — headless play never moved: a non-deterministic headless orchestrator hands its hosts `dt = 0` (`SubsystemOrchestrator.GetDeltaTime`); kernel hosts keep their own clocks, this one advanced playback by `dt`. ⭐ The Replay Browser keeps its own wall clock when handed none | `ReplayBrowserSubsystem.Update` | ⛔ not by changing the orchestrator's `dt` — every headless host would see it |
| 🔴 **FOUND LIVE AND FIXED** — `GET/POST /map/layers` answered 503 on every host but the editor: only the editor's director attach supplied the layer control. ⭐ The route falls back to the ACTIVE provider's map — the pack builds a layer control over every host's gizmo buffer (`MapInteractionPack.LayerControlFor`) | `DebugApiHost.LayerControl()` | RB-8; CGF and IG gain it too |
| ⚠ `EditorFileOpsIntegrationTests` cleared the process-global `ComponentTypeRegistry` while other classes ran: the recording rails (`RB2_*`, `RB5_*`) went red 2 of 3 full-suite runs, green alone | the suite's existing serial collection (`PanelSnapshotTestCollection`, "any process-global") | ⭐ adopted, not a new collection — green 4 / 4 full runs after |

Rails: `TheClusterControlRoutesTests.RB6_*` ×2 (lanes and events from the index, a lane seek; a host with no index says so), `RB7_*` (a `SelectEntityCommand` on the
shown world, never a state write); `ReplayBrowserSubsystemTests.RB7_*` (⭐ red-proved twice on the way: no bus swap ⇒ never applied; no headless history
handler ⇒ back did not move it); `EcsSelectionStateTests.RB7_AViewOverAWorldProvider_FollowsTheShownWorld`; `SubsystemOrchestratorTests.HeadlessMode_Run_RunsTheFrameBoundaryWork_BeforeEachUpdate`.

**The live check** *(`2026-10-26`, backend)*: ua-tank-ammo recorded by a headless editor (one node, 1193 frames), then a `-m replaybrowser` host driven
over plain HTTP through every §2 row — once `--headless`, once windowed under Xvfb.

| §2 row | headless | windowed |
|---|---|---|
| exercises · open newest at 1 s · open by path · status (`browser`: frame 9 of 1193, span 16.7 s) · stop → Idle | ✅ | ✅ |
| play 1 s (60 frames) · pause · step · rate 2 | ✅ *(after the `dt = 0` fix)* | ✅ |
| seek `atSeconds` · `frame` · `frames: -1` · rewind · `next` change ± (found, frames 9 / 0) · `cause` (frame 41) · `next` lane (none after 101: said so) | ✅ | ✅ |
| entities (30) · typed entity dump · brain · journal · journal history (4 entries) | ✅ | ✅ |
| lifecycle search (span 0–1192) · condition search (3 hits) · diff capture → seek → compare | ✅ | ✅ |
| `POST /selection` · `GET /selection` · second unit · selection history back → the first | ✅ | ✅ |
| export job (frames 0–60, changelog, one unit) · playback history back / forward · view merged / node | ✅ | ✅ |
| timeline lanes (9, indexed) · lane events · a user lane | ✅ | ✅ |
| `GET /view` · follow | ✅ says "no map canvas" (409 on follow) — truthful headless | ✅ camera, follow |
| focus · debug-settings · `/map/layers` | ✅ | ✅ |
| `GET /events` at frame 101 | `[]` — the frame carries none; ⚠ a non-empty read is proven by `RB5_*`, not live | same |

⚠ `GET /capabilities` on a headless host before the first open reports `world.read: false` — the cells are measured from what is wired NOW, and no
world exists until a recording opens. ⛔ Not a defect; an agent opens first.

## 8. ⭐ MEASURED — an AAR session over HTTP, end to end *(backend, `2026-12-31`; user: "verify whether this method allows deep enough analysis without instrumenting the code")*

📐 `s6-traffic-stop` run LIVE for ~64 s on the headless editor (`HROT_PARALLEL_SIM=1`), the recording kept (`POST /exercises/keep`), reopened (`POST /replay {exerciseId, waitForReady}`) and analysed with `curl` only.

| ⭐ works — and how deep | measured |
|---|---|
| search the WHOLE recording for a condition (`POST /replay/search`) | ~2–3 s over 9 880 frames; first frame of `Custody.Restrained == 1` = frame 7105 (sim 51.989) |
| seek by frame / sim time / next change of a unit (`POST /replay/seek`) and read the world PAUSED (`GET /entities/{id}`) | every component, e.g. `Custody`, `Demeanour`, `BehaviorState` (origin, since) |
| ⭐⭐ a behaviour's ENTIRE blackboard at any frame (`BrainDiagnostics.BehaviorParameters` in the entity dump) | the patrol's private traffic-stop state (phase, car, officer, stand, timers) and the officer's (phase, walk target, exit / boarding sub-state) — no log line needed |
| the brain readout (`GET /entities/{id}/brain`) and the journal history (`/journal/history`, with frames) | 📌 it showed a real defect: `Arrest` started 3× in 3 ticks (CE-13385's talk re-sends the order until replaced) |
| step (`POST /sim/step`) | exact: 1 step = 1/60 s |
| ⭐ a component BREAKPOINT fires DURING REPLAY PLAYBACK (`POST /breakpoints` + `/sim/play`) | paused itself at sim 51.989 — the search's frame |
| diff two recorded moments (`/diff/capture` → seek → `/diff/compare`) | down to `BrainDiagnostics…Patrol.Stop.Ordered 0 → 2` |
| 📌 a defect visible ONLY in the recording | the traffic-stop patrol's beacon FLICKERS (`VehicleLights.Emergency` 3 → 0 → 3, 222 changes / min): `EmergencyRunBehavior.SetBeacon` writes the beacon bit, ⛔ not the crew's switch (`BeaconSwitchBit`) that `LightRuleSystem` keeps |

| gap (each measured) | ✅ CE-3935 — how it was closed |
|---|---|
| G1 `POST /entities/{id}/journal/break` (and every breakpoint) missed a change after a SEEK BACK | the playback sets the world version to the recorded tick, so a seek back left it below the breakpoint's last scan and every restored chunk was skipped ⇒ `DataBreakpointSystem` rescans when the version goes backwards (rail `CE3935_AWorldVersionBelowTheLastScan_RescansTheRestoredChunks`), and it runs after the playback restore |
| G2 `POST /replay/seek {frames:±n}` counted from the replay CLOCK, which sits up to ~2 s of wall from the frame on screen | counts from the frame ON SCREEN (`IRecordReplayController.CurrentReplayFrameWallTicks`) |
| G3 a behaviour's own fields were not searchable | they were — `$type: BehaviorParam` — but only by hash, an unbindable path silently matched nothing, and `Changed` matched every frame ⇒ `"Behavior": "<name>"` (and `"Slot"`), an unbindable one is an error, `Changed` is exact (5 phase changes, was 2861 hits) |
| G4 entity references were local handles | `GET /entities/{id}` → `references`: every handle in the dump → its network id |
| G5 `durationSeconds: 3600` | the master's length (the UI cache learned it only from transactions it started) |
| G6 the running behaviour a bare hash | `GET /entities/{id}` → `doing` |
| G8 a breakpoint checked once per TICK, and a tick applies every recorded frame due (📐 a headless live run records ~156 frames / s) ⇒ a condition holding between ticks never fired (two journal entries 0.03 s apart: one stop) | ⭐ `PlaybackTickSystem` puts EVERY frame it applies through the debugger's frame check (`IReplayFrameCheck`, installed by `DataBreakpointSystem` at construction on the world its manager watches — editor and CGF alike) and stops ON a hit; `POST /replay/advance-frames {count}` advances by recorded frames through the same check (`/sim/step` stays TIME). Rails `CE3935_ATickThatAppliesSeveralFrames_ChecksEachFrame_AndStopsOnTheHit` (red-proved), `CE3935_AdvanceFrames_CountsRecordedFrames_AndStopsOnTheHit`; live: stops at frames 4685 / 4688 / 5598 = the journal's |
| G4b the dump's references were only MAPPED beside it | written IN PLACE as network ids (`"HeldBy": 1008`) — only the two forms entity-typed fields produce, ⛔ no number guessed; the brain readout's contacts by their typed unit |
| G5b the cluster API read the same 3600 s (the orchestrator subsystem's own copy of the editor's reading) | ONE reading on `OrchestratorCore.ReplayDuration` (the master's length) for both hosts — measured on `--mode all`: 92.0 s |
| G9 ✅ CLOSED `2027-01-01` (CE-13431, terrain): the CGF node's ONE manager (`DataBreakpointComposition`, CE-3938) rides its `AiDebugSurface` (`Breakpoints`), and the service's `_bpManager` resolves "the editor's own, else the active perspective's surface's" — the same rule as the BTree / HSM sessions; rail `TheClusterAiDebugSurfaceAnswersTests.CE13431_G9_*`. ⛔ WAS: on a cluster node (`--mode all`, perspective Scenario = CGF) `POST /breakpoints` / `journal/break` answer `NOT_SUPPORTED_HERE` (as the guide says: editor only) — CGF builds a breakpoint manager for its own UI, the cluster API does not reach it | ⭐ `advance-frames`, search, seek, the dump and the brain readout DO run there (one `DebugApiService` for every host; the replay advance through the node's replay handler) |
| G10 ✅ CE-3939: a replay SEEK on a `--mode all` cluster crashed the whole process (a door's managed `TerrainObjectKey` restored present-but-null on the SimHost node) | ⭐ a RECORDER hole: a managed component written through a command buffer never reached a delta frame (its chunk was bumped by 1, not stamped with the world version) — every replica door's key, frames 1–59 ⇒ stamped now; a fresh cluster recording seeks and advances clean. Also: CE-3942 (an entity created after the capture in a tick) |
| G11 ✅ CE-13440 (`2027-01-01`, tutorial; windebug measured it): an unfiltered `search` answered `networkId: null` for most hits | ⛔ the handles were looked up in a reader standing at ANOTHER frame. ⇒ the scan itself reads whose a hit is, from the world at the hit's frame (`RecordingSearchService.StampIds`; a unit removed on that very frame: from the frame before) and carries it in `SearchResultDto.NetworkId` / `LifecycleSearchResultDto.NetworkId`. The panel's single-file hits keep their own click path (`FederatedId`) |
| G12 ✅ CE-13440: `GET /exercises` did not list a recording copied in | the route adds what `RecordingGroupInventory` (the Replay Browser's scan) finds on this machine's disk, marked `"source": "disk"`. ⛔ NOT put into the master's inventory: that reads the ledger only (AQ108 D28, CE-3561), so a stranger is never offered for export or discard |
| G13 ✅ CE-13443: a SHARED object was written as `"<<circular reference>>"` (`GET /tkb/types/{id}`, `/entities`) | `DtoDiagnosticMapper` guards the current PATH only: shared ⇒ written again, a real cycle ⇒ cut, deeper than 24 objects ⇒ `"<<too deep>>"`, a `Type` / delegate ⇒ its name |
| G14 ✅ CE-13467 (`2027-01-01`; 🔒 user: *"the read-only open from a path wherever it is without copying; that is the most frequent use"*): only a recording in the host's own store could be opened | ⭐ `POST /replay {path}` on every host: a folder or one `.fdp`. `RecordingMounts` (exercise id → its files, this process) is asked at THREE places: the node's reader (`EcsRecordReplayController.PrepareReplayAsync`), the master's "nobody holds it" refusal, and the timeline index (kept in `{staging}/cache/mounted-recordings/`, ⛔ never beside the recording). The owner is never disturbed: every read shares the file (`RecordingSidecar`; `File.ReadAllText` would make its next checkpoint fail on Windows); a half-written last frame is not a frame (`PlaybackController`). ⚠ A node in ANOTHER process does not know the mount: it listens |
| G7 a body-less POST answers HTTP 411 | ⛔ kept (the `HttpListener`'s rule; replacing the server is not worth it — user `2026-12-31`): the guide's gotcha says send any body, `-d ''` |

⭐ The procedure for an agent: [RUNBOOK_Replay_Analysis_Over_Http.md](RUNBOOK_Replay_Analysis_Over_Http.md).
