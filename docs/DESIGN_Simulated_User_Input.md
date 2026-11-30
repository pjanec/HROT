<!--STATUS
state: LIVE
build-state: DESIGN (revised after the independent review, §6 — the §3 rows it overturns are marked)
updated: 2026-11-30
current-answer: §1 the decision; §6 the review and the REVISED decisions (R-1 … R-13) — where §6 and §2/§3 disagree, §6 wins
stale-below: nothing
known-rot: §3 U-1 (BeginFrame by the canvas — superseded by R-8), U-3 (position rule — R-7 + §7.1), U-6 (ImGui order — R-3), U-7 (/ui prefix — R-1), U-9 (answered — R-5); §6 R-12 (withdrawn — §7.1). §2 is redrawn to the revision
known-conflict: none
related-designs:
  - DESIGN_Debug_Api_Http_Only.md — OWNS the debug API's surface (HTTP only, the route table, /help); this file adds the UI-INPUT routes to it
  - designs/devices/DESIGN_Simulated_Devices.md — OWNS the device HUD and its virtual panel (§3.13e: PanelButton kind/index, DevicePanelClick, the encoder); layer 2 addresses ITS buttons
  - DESIGN_Threaded_Simulation_Presentation.md — OWNS the two worlds (S, A) and D-9 (UI writes are commands into S); injected input enters A exactly as a user's does
  - RUNBOOK_Cluster_Debugging_Over_Http.md — OWNS how to start the process the routes are called on
-->
# Simulated user input over the debug API — *interact with the UI as a user, with the window hidden* (ui, `CE-1994`)

🔒 **User, `2026-11-30`:** *"can we add some ai debug HTTP for simulating user interaction? … maybe a general simulated keypress and click on the app window level
might be useful — only if there is no better and more focused way — like a way to focus and/or click a concrete element identified somehow (not relying on exact
coordinates). the way should work also if the window is hidden, i.e. not via moving operating system mouse pointer and simulating hw key presses."*

📌 **Why now:** `CE-1993` — every device HUD click and hotkey was lost on the threaded editor, and nothing could see it: the scripted station presses on S, the
rails registered the event by hand on one world, and no HTTP route reaches the UI's input. ⭐ An agent must be able to drive the REAL UI path.

## 1. The decision

⭐ **Two layers, the focused one ON the generic one, both inside the process** (no OS pointer, no hardware events — a hidden window works the same):

| layer | what | why |
|---|---|---|
| **① input injection** | `InjectedInput` — a decorator over the host's real `IInputProvider`: an HTTP request QUEUES synthetic events (key down / up / press, mouse move / button / wheel); the UI thread applies them at the START of its next frame, merged with the hardware's | ⭐ every consumer (the map, the station, the device panel, the keymap readers) reads `IInputProvider` — one seam, nothing downstream knows |
| **② element addressing** | `GET /ui/hud` lists the BOUND device's HUD buttons **from the frame the station hit-tests**; `POST /ui/hud/click {element}` resolves the element there and clicks its centre THROUGH ①; `POST /ui/hud/key {element}` presses its own hotkey THROUGH ① | ⭐ named, never coordinates; ⭐ the click still runs the hit test, the key routing (shadowing), `DevicePanelClick`, the encoder, the flush and the A→S crossing — the path `CE-1993` broke |

**Rejected:**
- calling `DevicePanelClick.Press` from HTTP — skips the hit test and the key routing, half of what the routes exist to exercise.
- OS-level injection (`xdotool`, `SendInput`) — needs a visible, focused window; ⛔ the user's hidden-window requirement.
- the scenario grammar's `do: click` — runs on the SCRIPTED station on S; that is why `CE-1993` stayed hidden.
- a per-widget API for every panel — ⛔ N surfaces; layer ② is the pattern (a panel that publishes its elements gets addressing), ImGui panels get layer ① only (§3 U-6).

## 2. Diagrams *(revised `2026-11-30` after the review, §6, and the user's rulings, §7)*

```mermaid
classDiagram
  direction LR
  class IInputProvider { <<existing, Fdp.Presentation>> every member: edges · levels · MouseDelta · GetKeyPressed · capture · SetCursorLocked · SetMousePosition · gamepad }
  class RaylibInputProvider { <<existing>> the hardware — built ONLY by InputProviders }
  class InputProviders { <<NEW, Fdp.Presentation>> Shared : InjectedInput — the ONE factory (MapCanvas's fallback and every host) }
  class InjectedInput { <<NEW>> Queue(SyntheticInput) · BeginFrame(frameNo) idempotent · held-key timeout · LastApplied }
  class ImGuiInputFeed { <<NEW, Fdp.Presentation>> Frame(IInputProvider) — rlImGui's event step, reading the WRAPPED provider }
  class ClickLatch { <<existing>> Tick — the "before input is polled" boundary }
  class MapCanvas { <<existing>> Input }
  class PossessionStation { <<existing>> BoundDevice · ViewLayer · camera.Viewport }
  class PanelButtons { <<existing, GizmoMap.Contracts>> Find · CentreOnView · Hit }
  class UiInputService { <<NEW, debug API>> Input() · Hud() · ClickHud() · KeyHud() }
  class ImGuiElements { <<NEW, Fdp.Presentation>> IdOf(path) · Activate(path) · Type(path, text) — cimgui internals }
  class DebugApiRouteSides { <<existing>> UiPrefixes + "/ui" }
  InjectedInput ..|> IInputProvider
  InjectedInput o-- RaylibInputProvider : wraps
  InputProviders --> InjectedInput : one per process
  ClickLatch ..> InjectedInput : BeginFrame at the same boundary
  ImGuiInputFeed --> IInputProvider
  MapCanvas --> IInputProvider
  UiInputService --> InjectedInput : Queue
  UiInputService --> PossessionStation : via MapInteractionPack
  UiInputService --> PanelButtons
  UiInputService --> ImGuiElements
  DebugApiRouteSides ..> UiInputService : runs it on the UI thread
```
*What the picture shows that prose hid:* ONE provider per process (the factory), and ImGui reads it like every other consumer — ⇒ a person and an agent drive ONE input, in parallel; no reader can see the hardware without the injection.

```mermaid
sequenceDiagram
  participant H as HTTP thread
  participant Q as UI queue (/ui is a UI prefix)
  participant U as UiInputService
  participant I as InjectedInput
  participant L as process frame loop
  participant G as ImGui (ImGuiInputFeed)
  participant P as MapCanvas → PossessionStation
  H->>Q: POST /ui/hud/click {element:"POWER"}
  Q->>U: (UI thread, drained before canvas.Update)
  U->>U: refusals (no device 409 · LOOK/locked 409 · occluded 409 · latching D-135 409)
  U->>U: name → (kind,index) · PanelButtons.Find · CentreOnView(camera.Viewport)
  U->>I: Queue(move · Fire binding down · up next frame)
  L->>I: BeginFrame(n) — at the ClickLatch boundary
  L->>G: ImGuiInputFeed.Frame(wrapped) — position = the injected point ⇒ WantCaptureMouse judged there
  L->>P: canvas.Update → HandleInput → hit test → DevicePanelClick → encoder → A→S
  H->>Q: POST /ui/imgui/activate {path:"Properties/Apply"}
  Q->>U: ImGuiElements.Activate → igActivateItemByID(id) — applied by ImGui next frame
```

```mermaid
graph TD
  F[InputProviders.Shared — one InjectedInput per process] --> ED[Editor MapCanvas]
  F --> PL[Player MapCanvas + camera keys + gizmo undo]
  F --> CG[CGF / ReplayBrowser / SimHost MapCanvas]
  F --> IM[ImGuiInputFeed — every ImGui panel]
  F --> DR[the former direct readers: SensorView · MapViewModeLayer · AudioLayer · MenuShortcuts · tooltip · MapStatsOverlay · PerformanceOverlay]
  RL[direct Raylib.Is* / new RaylibInputProvider outside the factory] -. ⛔ rail fails .-> F
  API[EditorSubsystem DebugApiHost / ClusterRunner DebugApiHost — Player, CGF] --> SVC[UiInputService]
  HL[headless: no canvas] -. 501 .-> SVC
```
*What the module picture shows:* the injection reaches every host and every reader BY CONSTRUCTION; the only host without it is headless, and it says so.

## 3. Decisions

| # | decision | why |
|---|---|---|
| U-1 | ⭐ **`InjectedInput` decorates the host's provider ONCE, where it is made** (`new MapCanvas(new InjectedInput(new RaylibInputProvider()))` — editor, Player); it holds a thread-safe queue; `BeginFrame()` (called by the canvas at its frame start) moves the queue into the frame's state | ONE seam; the decorator is invisible downstream |
| U-2 | ⭐ **a synthetic event lasts ONE frame for a press, and a HELD state until released**: `press` = down this frame, up the next (pressed + released edges exactly as hardware gives them); `down` / `up` hold until the matching event; a click = move, button down, button up on the NEXT frame | the readers use edges (`IsKeyPressed`) and levels (`IsKeyDown`) — both must look like hardware |
| U-3 | ⭐ **merged, never replacing**: injected OR hardware for keys / buttons; an injected mouse POSITION wins for the frame it is set and stays until the hardware mouse moves | a human at the machine keeps working; the agent's click lands where it aims |
| U-4 | ⭐ **layer ② resolves names from the device's TYPE** (`DeviceDefDto.Elements`: name → (kind, index) — the encoder's own `Encode`) and the POSITION from the station's kept HUD frame (`PanelButtons.Find` + `CentreOnView`) — ⛔ never from a caller's coordinates | the same mapping the click uses; a renamed or moved chip cannot drift |
| U-5 | ⭐ **every route answers what it could not do**: no window / no input provider ⇒ 501; nothing possessed / no device bound ⇒ 409 with the state; an element the type lacks ⇒ 404 naming the type's elements; an element not drawn this frame (hidden, greyed) ⇒ 409 with its state | a silent success is how `CE-1993` hid |
| U-6 | ⭐ **ImGui panels are reached through layer ① only**: `InjectedInput.BeginFrame` also feeds `ImGuiIO` (`AddKeyEvent`, `AddMousePosEvent`, `AddMouseButtonEvent`) for the same events | ImGui reads raylib directly (`rlImGui`), never `IInputProvider`; ⛔ an element API for ImGui widgets is out of scope (no stable element ids) |
| U-7 | ⭐ **the routes are the editor's debug API** (`DebugApiHost`, documented in `DebugApiRouteDocs` → `/help`); they run on the UI side through `MainThreadJobQueue` (the UI queue in the threaded editor) | the existing UI-route hop; one API |
| U-8 | ⭐ **the answer is "queued", and `GET /ui/input` says what was APPLIED** (frame number, the events) — a caller that needs the effect polls the state it expects (the device's HUD state, `/entities/{id}/state`) | the effect lands a frame or more later (threaded: a tick more) |
| U-9 | ⚠ **the Player**: it serves HTTP (`multiplayer-cycle.py --p1-port`); ⛔ how its port reaches its canvas is NOT measured — the build measures it first, and if it has no UI-route hop the Player gets layer ① later (said, not silent) | open row |

## 4. Routes

| route | body | answer |
|---|---|---|
| `POST /ui/input` | `{key:"P"}` (press) · `{keyDown:"Shift"}` · `{keyUp:"Shift"}` · `{click:{x,y,button}}` · `{move:{x,y}}` · `{wheel:1}` · or `{events:[…]}` | `{queued:n, frame}` |
| `GET /ui/input` | — | the last applied events and the frame they were applied in |
| `GET /ui/hud` | — | `{device, type, buttons:[{name, kind, index, hotkey, state, x, y, w, h}]}` from the kept frame; 409 when nothing is bound |
| `POST /ui/hud/click` | `{element:"POWER"}` | `{element, at:{x,y}, queued}` |
| `POST /ui/hud/key` | `{element:"POWER"}` | `{element, key:"P", queued}` |

## 5. How it is judged

| rail | asserts |
|---|---|
| U-R1 `InjectedInput` | a press is pressed one frame and released the next; down / up hold; merged with a fake hardware provider; the position rule; 0 B per steady frame |
| U-R2 `UiInputService` | name → kind/index from the type; the centre from the kept frame; every refusal (501 / 409 / 404) with its message |
| ⭐ U-R3 the threaded path | two worlds as `StagedPresentation.Compose` makes them, a possessed man with a device bound; `POST /ui/hud/click {POWER}` ⇒ after the frame(s) the device's press counter on S moved — 🔴 red-proof: `CE-1993`'s registrations removed ⇒ red |
| U-R4 a live run | the windowed editor under xvfb, hidden window: load `dv-ltd-procedure`, Preview, possess Observer, `POST /ui/input {key:"B"}`, `POST /ui/hud/click {POWER}` ⇒ the designator's HUD reads ON |

## INVENTORY *(measured `2026-11-30`)*

- `scripts/cbm.sh search_graph name_pattern=".*(Inject|Synthetic|Simulated|Fake|Scripted|Virtual)(Input|Key|Click|Mouse).*" label=Class` → 6, all test fakes (`Map3DTests.FakeInput`, `MapCursorTests.FakeInput`, NodeEditor's) — ⛔ no production injection seam.
- `IInputProvider` (`FDP/Engine/Fdp.Presentation/Vis2D/Abstractions/IInputProvider.cs`); the one production implementation `RaylibInputProvider`; built in 2 hosts (`EditorSubsystem.cs:1749`, `PlayerApplication.cs:650`); CGF / ReplayBrowser / SimHost canvases have none.
- `PanelButtons.Find` / `CentreOnView` / `Hit` / `ToCanvas` (`GizmoMap.Contracts`) — the click mapping and its inverse exist (`PanelButtonsTests`).
- `MainThreadJobQueue.RunOnMainThread` with the UI queue for UI routes in the threaded editor (`MainThreadJobQueue.cs:32`); `POST /view/sensor` is a UI route.
- ImGui: `rlImGui.Begin()` (`FdpApplication.cs:79`) reads raylib; `ImGui.GetIO()` is reachable.
- ⚠ Index coverage cannot be checked through the CLI.

## 6. Independent review `2026-11-30` — what it found and how the design changes

⭐ A separate reviewer verified the design against the source (its queries: `search_graph` over injection/fake/input-provider class names → 8 and 15; `search_code "new RaylibInputProvider"` → 18). The two blockers were re-checked by hand (`DebugApiRouteSides.cs:20`, `MapCanvas.cs:269`). ⭐ The two-layer shape stands; these change how it is built.

| # | sev | layer | finding (evidence) | ⭐ revised decision |
|---|---|---|---|---|
| R-1 | 🔴 blocker | ② | `/ui` is not in `DebugApiRouteSides.UiPrefixes` (`:20`) ⇒ in the threaded editor the route drains on the SIM worker (`EditorSubsystem.cs:3154`) and reads the station / `ViewFrame()` off the UI thread | add `"/ui"` to `UiPrefixes`; extend `DebugApiRouteSidesTests` (supersedes U-7's "runs on the UI side" as an assumption) |
| R-2 | 🔴 blocker | ② (and ① mouse) | `MapCanvas.cs:269` returns on `IsMouseCaptured` = ImGui's `WantCaptureMouse`, computed from the HARDWARE pointer ⇒ in a hidden window a click / hotkey is dropped silently when the real pointer sits over a docked panel | the decorator owns capture: ImGui is fed the injected point (R-3), so capture is judged where the click aims; a chip under a panel ⇒ 409 *"occluded by `<panel>`"* |
| R-3 | major | ① | `rlImGui.Begin` runs AFTER the canvas and queues the hardware position last (it wins); it drains `GetKeyPressed`/`GetCharPressed`; skipped on X-4 map-only frames; shell hotkeys read ImGui (`KeyRouter.cs:89`) | ⭐ one input for both: rlImGui's event step moves into `Fdp.Presentation` and reads the DECORATED provider (position, buttons, keys, `AddInputCharacter` for text) — supersedes U-6. 🔒 **user `2026-11-30`: approved — *"we want the imgui panels driven"*** |
| R-4 | major | ① | ⛔ not the single seam: direct raylib reads in the Player (`PlayerApplication.cs:1319, 1368, 1381-1399`), `PerformanceOverlay.cs:54`, `ReplayBrowserSubsystem.cs:496`, `SensorView.cs:63`, `MapViewModeLayer.cs:148`, `AudioLayer.cs:86`, `MenuShortcuts.cs:164`, `EditorSubsystem.cs:3587`, `MapStatsOverlay.cs:119`, `ClickLatch.Tick` | 🔒 **user `2026-11-30`: *"nothing should read keyboard and mouse directly"*** ⇒ EVERY one is routed through the provider (none out of scope); a rail greps for new direct `Raylib.Is*` / `new RaylibInputProvider` outside the one factory |
| R-5 | major | ① | ⛔ the host claim was wrong: `MapCanvas(IInputProvider? input = null)` falls back to `new RaylibInputProvider()` (`MapCanvas.cs:29`) ⇒ CGF, ReplayBrowser, SimHost read hardware too; every host builds its station through `MapInteractionPack.Build` (`:687`). U-9 answered: the Player is served by ClusterRunner's `DebugApiHost` (`Program.cs:494-516`) | ⭐ decorate ONCE in the shared factory (the `MapCanvas` fallback) — every host by construction; the routes resolve the station through the pack, not editor fields; 501 only when headless |
| R-6 | major | ① | the interface also has `MouseDelta`, the `GetKeyPressed` queue, capture flags and DEFAULT-bodied `SetCursorLocked` / `SetMousePosition` / gamepad members (`IInputProvider.cs:24-52`) — an unforwarded default silently breaks the first-person lock for real users | the decorator implements EVERY member: delta from injected moves, injected presses enqueued in `GetKeyPressed`, defaults forwarded; a reflection rail asserts every member is declared on it |
| R-7 | major | ① | "the position stays until the hardware moves" cannot be judged: `EnableCursor` re-centres (`RaylibInputProvider.cs:62`); GLFW's cursor set is a no-op on an unfocused window (GLFW documented, not measured) | hardware motion = a non-zero raylib delta while unlocked; the decorator owns `SetMousePosition`; `/ui/hud/click` ⇒ 409 while LOOK / locked |
| R-8 | major | ① | `canvas.Update` is skipped on X-4 frames (`EditorSubsystem.cs:3317`) and by the Player when not owning the map (`:1001`); several canvases in `--mode all` | one `BeginFrame(frame)` per PROCESS frame at the loop boundary beside `ClickLatch.Tick` / `DrainAll` (`Program.cs:707-722`), idempotent per frame number — supersedes U-1's "called by the canvas" |
| R-9 | major | both | a minimised window may block the loop (no host sets `AlwaysRunWindow`; raylib behaviour from memory, not measured); no timeout on main-thread jobs | a job timeout ⇒ 503 *"UI loop not running"* (hidden mode is fine: its loop runs) |
| R-10 | minor | ② | `PanelHotkey` may be a mouse / pad / wheel source (`RaylibKeyCodes.Of` → 0); keymap rows are rebindable and modifiers shadow (`KeymapReader.cs:111-128`); Fire may be rebound off LMB | `/ui/hud/key` presses what the KEYMAP binds (`KeymapReader.ChordOf`), modifiers released; the click uses Fire's binding |
| R-11 | minor | ② | the view size must be the station's `camera.Viewport` (`PossessionStation.cs:2092`, incl. `ViewportOverride` / film); no one-frame lag — the job drains (`:3363`) before `canvas.Update` (`:3386`), same `ViewFrame` | resolve with the station's viewport; U-8 says "applied the same / next frame"; add the latching-chip refusal (D-135) |
| R-12 | minor | ① | the listener is `localhost` and opt-in (`DebugApiHost.cs:121`, `HROT_DEBUG_API_PORT`), but injection on a trainee Player could drive a scored exercise | ⛔ **WITHDRAWN `2026-11-30`** (user: *"can't the injection work in parallel to physical user input all the time?"*) — the API is already localhost + opt-in and can change the sim directly; a click adds no power ⇒ no second variable (§7.1) |
| R-13 | reuse | — | `MockInputProvider` (Fdp.Presentation.Tests), `ManualChordInput` (`KeymapReader.cs:215`); `ClickLatch.Tick` already marks "before input is polled" | U-R1 / U-R2 build on them; R-8's site is `ClickLatch.Tick`'s |

⭐ **Verified correct by the reviewer:** the `IInputProvider` / `RaylibInputProvider` facts; `PanelButtons` and `CentreOnView` as `ToCanvas`'s inverse; `DeviceInputEncoder.Encode` name → (kind, index) (D-146); the click on the Fire row; `UiQueue` + `/view/sensor`; the headless editor builds no canvas; rlImGui reads raylib directly; `CE-1993`'s fix and rail exist (U-R3's red-proof target); no production injection seam; hidden mode keeps the loop running; rejecting `do: click`.

## 7. User rulings `2026-11-30` and ImGui elements

🔒 **User, verbatim:** *"oh, nothing should read keyboard and mouse directly"* · *"yes make the imgui input consistent with other so it reads wrapped input source. we want the imgui panels driven."* · *"why opt-in variable, can't the injection work in parallel to physical user input all the time"* · *"approved, A first (or maybe only A as long as we can live with that)"*

### 7.1 Always on, in parallel with the person

| case | rule |
|---|---|
| both move the mouse | the injected position holds for its click; the next REAL motion (non-zero raylib delta while unlocked) takes the pointer back |
| a held injected key never released | auto-released after 5 s (`GET /ui/input` reports it) |
| injected click during a person's drag | buttons are OR-ed; the drag goes on |
| the person cannot see the agent's click (the OS pointer never moves) | a brief marker at each injected click |

### 7.2 ImGui elements — option A: by ID path, activated by ImGui itself

⭐ **The proven solution:** Dear ImGui's Test Engine addresses a widget by its ID path (`"Window/Button"`); an ID is the hash of the window name, the `PushID` scopes and the label. ⭐ **Measured:** ImGui.NET 1.91.6.1's native `libcimgui.so` exports the internals A needs — `igImHashStr`, `igGetIDWithSeed_Str`, `igFindWindowByName`, `igActivateItemByID`, `igFocusItem`, `igScrollToItem`, `igSetFocusID`; ⛔ it has NO test-engine hook (no per-frame item list) — that is option B (our own cimgui build), ⛔ not built unless A proves insufficient.

| route | does |
|---|---|
| `POST /ui/imgui/activate {path}` | id = hash of the path, seeded by the window's id; `igActivateItemByID(id)` — ImGui activates it next frame as a nav activation (button pressed, checkbox toggled, tree node opened, input text enters edit) — ⭐ no coordinates, ⭐ no `NavEnableKeyboard` (so no arrow-key change to the map) |
| `POST /ui/imgui/type {path, text, enter}` | activate, then the text through `InjectedInput` (→ `AddInputCharacter`), Enter if asked |
| `POST /ui/imgui/focus {window}` | `igFocusWindow(igFindWindowByName)` — then layer ① keys go to it |

| ⚠ the limits of A (stated, not hidden) | answer |
|---|---|
| no listing — the caller must know the path (usually the visible label; `GET /panels` names the windows) | window not found ⇒ 404 naming the open windows; ⛔ an unknown LABEL cannot be detected without B |
| path syntax: `PushID(int)` scopes as `#3`; a child window's items are seeded by the CHILD's id | the path grammar covers both; documented in `/help` |
| a widget not submitted this frame (clipped list row, collapsed header) is not activated | the route verifies the next frame (`igGetHoveredID` / the item's effect) where it can, else answers *"requested, unverified"* — ⛔ never a silent success |
| ⚠ **to measure before building:** `ActivateItemByID` without `NavEnableKeyboard`; the child-window seed; a `##`/`###` label | a rail on a real panel (the Properties window) proves each |

⭐ **When A is not enough** (an agent that must DISCOVER widgets, repeated labels in tables, mouse-only widgets) ⇒ option B, the test-engine hook in our own native build — a new decision then, not now.
