<!--STATUS
state: LIVE
build-state: BUILT — TI-2 (§9, §10), TI-4 / TI-5 (§11), TI-3 (§12, §12.1) · §7.2a READY-TO-BUILD (tutorial)
updated: 2026-12-23 (§7.2a — the window list, a build deviation folded back, tutorial CE-18000) · 2026-11-30
current-answer: §9 AS BUILT (TI-2) — where §9 and §2/§6/§7 disagree, §9 wins; §1 the decision; §6 the review and the REVISED decisions (R-1 … R-13) — where §6 and §2/§3 disagree, §6 wins; §8 (coordinator) — where test input enters and the rows TI-1…TI-5
stale-below: nothing
known-rot: §7.2's limits table says "404 naming the open windows" — NEVER BUILT; §7.2a (tutorial, 2026-12-23, CE-18000) is the fold-back and supersedes that row's "no listing" as the whole answer. §3 U-1 (BeginFrame by the canvas — superseded by R-8), U-3 (position rule — R-7 + §7.1), U-6 (ImGui order — R-3), U-7 (/ui prefix — R-1), U-9 (answered — R-5); §6 R-12 (withdrawn — §7.1). §2 is redrawn to the revision
known-conflict: none
related-designs:
  - DESIGN_Debug_Api_Http_Only.md — OWNS the debug API's surface (HTTP only, the route table, /help); this file adds the UI-INPUT routes to it
  - designs/devices/DESIGN_Simulated_Devices.md — OWNS the device HUD and its virtual panel (§3.13e: PanelButton kind/index, DevicePanelClick, the encoder); layer 2 addresses ITS buttons
  - DESIGN_Threaded_Simulation_Presentation.md — OWNS the two worlds (S, A) and D-9 (UI writes are commands into S); injected input enters A exactly as a user's does
  - RUNBOOK_Cluster_Debugging_Over_Http.md — OWNS how to start the process the routes are called on
  - DESIGN_Scenario_Regression.md — OWNS the scripted station and the checks grammar; §8 here moves the station's input into A (TI-1) and adds the ui: do-row (TI-4)
  - designs/devices/DESIGN_Device_Clock_And_Pause.md — OWNS the device clock the input timers run on (DCP-4/5); TI-1's step 0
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

### 7.2a ⭐⭐ The window list — **§7.2 promised it, the build never delivered it, and a tutorial walk is what noticed** *(tutorial, `2026-12-23`, CE-18000)*

> ⭐ **AS BUILT `2026-12-23` (`308fb8bd`, obligation ⑤)** — part 1 (the window list) is BUILT exactly as drawn, with one simplification: there is no `IWindowNames` interface and no `HostWindowNames` class. ⭐ A plain `Func<IEnumerable<WindowName>>` registered on `ImGuiElements.AddWindowNameSource` does the same job with one type instead of three, and `WindowManager` registers its own contribution from its CONSTRUCTOR rather than a host wiring it. ⛔ Part 2 — the picker PANEL with the entries — is **not built**: it is `CE-18002`, and until it lands a walker can name a dialog but still cannot read what it offers.

⛔⛔ **This is a BUILD DEVIATION folded back (obligation ⑤), not a change of mind.** §7.2's limits table already says *"window not found ⇒ **404 naming the open windows**"*. 📐 Measured `2026-12-23` on `--mode editor`: the 404 names **none** — it says *"(GET /panels names the open panels; the name is the window's title, its ### id included)"* (`ImGuiElements.cs:81`), and `GET /panels` lists only INSTRUMENTED panels, which no dialog is. ⇒ the promise reads as kept and is not.

📌 **What it cost, measured on the T8a walk.** `scenario.new` opens the scenario picker. `focus {"window":"New Scenario"}` → 404 over five frames; `focus {"window":"New Scenario##picker"}` → ok. The window was open the whole time; only its NAME was unfindable, and the only way to learn `##picker` was to read `PickerWindow.cs:110` — which the `ai-debug-http` skill forbids (*"Do NOT derive API capabilities from engine source"*). ⚠ And the second half bites too: `activate` only HASHES the label, so `…/demo-city`, `…/Blank, on a terrain` and `…/Terrains` **all resolve** — ⛔ an unknown label is indistinguishable from a real one, so a walker cannot read what a dialog offers.

```mermaid
classDiagram
  direction LR
  class ImGuiElements {
    <<static, EXISTS — Fdp.Presentation.Raylib>>
    +WindowExists(name) bool
    +Resolve(path) Resolved
    +Focus(name) bool
    +KnownWindows IWindowNames   ⭐NEW — the host fills it
  }
  class IWindowNames {
    <<interface, NEW>>
    +Names() IReadOnlyList~string~
    +Sources() IReadOnlyList~string~
  }
  class HostWindowNames {
    <<NEW — Hrot.Editor>>
    +Names() the union, de-duplicated
  }
  class WindowManager { <<EXISTS>> +RegisteredWindows }
  class PanelSnapshot { <<EXISTS — Fdp.Diagnostics.Contracts>> +Instrumented }
  class PickerWindow {
    <<EXISTS — NodeEditor.UI, VENDORED>>
    +Snapshot() PickerSnapshot  ⭐NEW — plain record, NO new reference
  }
  class PickerSnapshot {
    <<record, NEW — NodeEditor.UI>>
    +WindowName  the ##picker addressing key
    +Title
    +Entries  id, label, group, enabled
    +SelectedId
    +Buttons  label, enabled
  }
  class AssetPickerPanel {
    <<NEW — Hrot.Editor.AiShared>>
    +Publish(PickerSnapshot)
  }
  ImGuiElements --> IWindowNames : asks when a name misses
  HostWindowNames ..|> IWindowNames
  HostWindowNames --> WindowManager
  HostWindowNames --> PanelSnapshot
  HostWindowNames --> AssetPickerPanel
  PickerWindow --> PickerSnapshot : builds
  AssetPickerPanel --> PickerSnapshot : reads
  AssetPickerPanel --> PanelSnapshot : publishes as a panel
```
*What the picture shows that the prose hid: ⛔ **the arrow that is NOT there** — `PickerWindow` does not reach `PanelSnapshot`. `NodeEditor.UI` references `NodeEditor.Core` and ImGui.NET only, while `PanelSnapshot` sits in `Fdp.Diagnostics.Contracts` (which drags in `Fdp.Core` + `GizmoMap.Contracts`) ⇒ publishing from the vendored tree would invert the dependency. The vendored side hands out a plain record; the HROT side publishes it.*

```mermaid
sequenceDiagram
  participant A as agent
  participant D as DebugApi
  participant E as ImGuiElements
  participant H as HostWindowNames
  participant P as AssetPickerPanel
  A->>D: POST /ui/imgui/focus {window:"New Scenario"}
  D->>E: Focus("New Scenario")
  E->>E: igFindWindowByName -> 0
  E->>H: Names()
  H-->>E: the names and their sources
  E-->>D: 404 plus the open window names, the picker among them
  A->>D: GET /panels/asset_picker
  D->>P: model
  P-->>A: {windowName, title, entries[], selectedId, buttons[]}
  A->>D: POST /ui/imgui/activate with the picker name and the row label
```
*What the picture shows that the prose hid: the walker never guesses twice — the 404 itself carries the name, and the panel carries the ENTRIES, so the label in the activate call came from the UI rather than from engine source.*

| ⭐ the decision | |
|---|---|
| ⭐⭐⭐ **the 404 NAMES the open windows, as §7.2 always said** — from a host-filled `IWindowNames` (the window manager's registered windows · the instrumented panels · any dialog that self-reports) | ⛔ the list says WHICH SOURCES it came from and is honest that it is **best-effort**, never *"these are all the windows"* — ⚠ an absence here is not evidence (the same rule as `in_degree` on a field) |
| ⭐⭐⭐ **the picker publishes a PANEL** (`asset_picker`), because a dialog is exactly what the window manager does not know and what a walk needs to READ | ⭐ one shared `PickerWindow` serves every New / Open / task picker (ruling 9) ⇒ one publisher covers them all |
| ⭐⭐ **the vendored tree gains NO reference** — `PickerWindow` exposes a plain `PickerSnapshot` record; `Hrot.Editor.AiShared` publishes it | ⛔ the rejected alternative: `PanelSnapshot` inside `NodeEditor.UI` |
| ⛔ **REJECTED: `GET /ui/imgui/windows` over a raw `ImGuiContext.Windows` offset read** | ⚠ `ImGuiWindow.Name` is the second field and is already read by offset (railed); `ImGuiContext.Windows` is hundreds of bytes in ⇒ a wrong offset reads garbage POINTERS and crashes rather than failing cleanly. ⭐ And it would be a second registry beside `/panels` |
| ⛔ **REJECTED: option B (our own cimgui build with the test-engine hook)** | ⭐ §7.2 reserves B for DISCOVERING WIDGETS; the picker's panel answers the widget half for the surface that needed it, at no native cost. B stays a later decision |
| ⚠ **what is still NOT solved, said plainly** | ⛔ an unknown LABEL in a window that publishes no panel is still undetectable — unchanged from §7.2, and still option B's job |

#### INVENTORY — what already exists, before the boxes above were drawn *(tutorial, `2026-12-23`)*

| query | total | what it settled |
|---|---|---|
| `search_graph {"name_pattern":".*AssetPickerLauncher.*|.*PickerWindow.*|.*PickerRequest.*","label":"Class"}` | **4** (`AssetPickerLauncher`, its tests, `PickerRequest`, `PickerWindow`) | ⭐ there is exactly ONE picker window class, in the vendored tree ⇒ one publisher covers every New / Open / task picker; ⛔ no second picker to unify with |
| `scripts/find.sh "No ImGui window named" --glob '*.cs'` | **3 files**, graph and grep agree | the 404 text has one home (`ImGuiElements.cs:81`) + one duplicate phrasing in `DebugApiService.UiInput.cs:478` ⇒ two call sites to fix, not N |
| `grep -rn "PanelIdLiteral|PublishSnapshot" GlobalMenuRegistry.cs` | the publish seam | ⭐ the pattern to COPY (`PanelSnapshot.DeclareInstrumented` → `CaptureEnabled` → `Register(viewModel)`); ⛔ nothing to invent |
| `grep -rn "PickerWindow" --include=*.cs Hrot FDP` (outside the vendored tree) | **3 non-test hits** | the hosts that open it — `PickerField`, `OrdersTab`, `TaskPicker` — all reach it through a shell `PickerRegistry`, which is where the publish hooks in |
| ⛔ coverage | — | `check_index_coverage` is NOT available through the CLI, so completeness is best-effort and is not claimed |



## 8. Testable player input — ONE input path for the regression run, the agent and the bug report *(coordinator, `2026-11-30`; user-approved; CE-4778)*

🔒 **User, `2026-11-30`:** *"my goal was to allow testing stuff the tests were not able to catch, like the device HUD buttons not-responding to clicks, and to make it possible to test the bugs by replicating user inputs … duplication is always undesired so if there is reasonable ways to use same input methods it is always welcome; not sure if we can apply that blindly, deterministic regression is not same as user bug report hunting."* · *"ok agreed, measure first yourself, only then we tell ui which way to go"* · *"yes go ahead writing the design on the testable player input (you can amend the one the ui lane prepared to avoid duplicating anything)"*

### 8.1 The picture

```mermaid
graph TD
  subgraph A["presentation world A (UI thread)"]
    HW[hardware mouse / keys] --> INJ[InjectedInput — layer ①]
    HTTP1["POST /ui/input · /ui/hud/* · /ui/imgui/* — layers ①②"] --> INJ
    REP["input replay (TI-3) — a recorded session"] --> INJ
    UIROW["scenario do-row ui: (TI-4) — windowed runs only"] --> HTTP1
    INJ --> PS[PossessionStation — hit test · key routing · ImGui capture]
    PS --> DPC[DevicePanelClick]
    SS["ScriptedStation — do: possess/press/click/control/handles (TI-1)"] --> DPC
    FR["fake replica do-row (TI-1)"] --> ENC
    DPC --> ENC[DeviceInputEncoder — the ONE encoder]
    ENC --> BUSA[A bus: DeviceInputEvent]
  end
  BUSA -->|A→S hop: Pull uplink, TakeUplinks| BUSS
  subgraph S["sim world S"]
    BUSS[S bus] --> DT[DeviceTickSystem]
  end
  OLD["⛔ before TI-1: ScriptedStation and fake replicas published on S"] -.->|skipped the A bus and the hop — where CE-1993 hid| BUSS
```
*What the picture shows that prose hid:* every input — a person, an agent, a recorded session, a scenario — reaches the device through ONE encoder and ONE hop. The sources differ only in how much of the UI they pass through above `DevicePanelClick`: the scripted station skips the hit test and the window, on purpose (§8.2), and the hit test is exactly what layers ①② add.

### 8.2 The decision — two jobs, one path below the UI

| source | job | determinism | passes through |
|---|---|---|---|
| ⭐ **`ScriptedStation` + the fake replica** (the scenario grammar, `DESIGN_Scenario_Regression.md` S1e-2, §12, §14, §16, §19) | **deterministic regression** (R-4277): headless, layout-free, every scenario | ✅ frame-exact | `DevicePanelClick` → the encoder → **A's bus → the hop → S** *(TI-1, new)* |
| ⭐ **layers ①② + §7.2** (this design) | **the real UI**: the hit test, key routing, ImGui capture, a widget that does not respond | ⚠ windowed; frame-exact only as far as the window is | everything above, plus the station's input |
| ⭐ **input record / replay** (TI-3) | **bug hunting**: a person's session reproduced | ⛔ best effort (a person's run is real time) | through `InjectedInput`, exactly as recorded |
| ⭐ **`ui:` do-row** (TI-4) | **a found UI bug kept as a regression**: the scenario drives layer ② | ✅ in the deterministic windowed run | layers ①② |

**Rejected:**
- *The scripted station as raw clicks through `InjectedInput`* — needs a window and a camera, so pixel positions depend on the layout; the headless suite (every scenario) loses determinism. ⛔ Not "the same method applied blindly" (user's caution).
- *Keep test input on S* — measured: it is the gap CE-1993 hid in (8/8 scenarios green with the bug present).
- *A switch, both paths* — two paths again (ruling 9), and the default would be the blind one.
- *A third HUD-click implementation for the routes* — `/ui/hud/click` resolves the element and clicks its CENTRE through ① (§1, R-2); ⛔ never a direct `DevicePanelClick` call from HTTP.

**Design docs checked:** `DESIGN_Scenario_Regression.md` §12/§16/§19 *applies* — the scripted station's grammar is unchanged, only the world it publishes into moves. `DESIGN_Threaded_Simulation_Presentation.md` D-9 *applies* — UI input is a command from A into S; TI-1 makes test input obey it. `DESIGN_Device_Clock_And_Pause.md` DCP-4/5 *applies* — the input timers run on the device clock (⏳ TI-1 step 0 below). `DESIGN_Debug_Api_Http_Only.md` *does not settle it* — it owns the routes, not where input enters.

### 8.3 Measured `2026-11-30` (`846aabe7e5`, `HROT_TEST_INPUT_VIA_A=1`, 48 scenarios: 42 dv-* with a golden + 6 tr-*)

| | test input on S (today) | test input on A |
|---|---|---|
| pass | 47/48 | 47/48, both runs |
| the two A runs agree (verdicts, times, golden diffs) | — | 48/48 |
| 1 / 4 / 8 sim threads (dv-ltd-procedure, dv-rws-lock, dv-drone-fly) | — | identical |
| ⭐ CE-1993 reverted (8 device scenarios) | 🔴 **8/8 pass — blind** | ✅ **7/8 fail — caught** |
| latency | — | a press lands ONE tick later (1/60 s), every run — the hop, as a person's press |
| cost | — | 17 dv goldens move by that tick or its knock-on (positions); verdict times move one tick in 10 scenarios |

The one red (`tr-device-replica-drop`) fails on S too. The map (file:line): S is `_nodeWorld` (`EditorSubsystem.cs:2274`), A is `_world` (`:2276`); the scripted stations were built over S (`DebugApiService.Panels.cs:160,174`) and `InputWorld` was S (`DebugApiService.cs:1178`); the hop copies S's bus registrations to A once (`StagedPresentation.cs:~96`), the UI's `Pull` carries A's events up (`StagingWorlds.cs:252`), `TakeUplinks` publishes them on S between ticks (`:209-219`).

### 8.4 The rows

| row | what | lane | state |
|---|---|---|---|
| **TI-1** (CE-4778) | the scripted stations and the fake replicas publish into A whenever A exists (the threaded editor); the measurement switch is removed; the 17 goldens re-recorded once, their diff shape reported | coordinator | ✅ step 0 MEASURED (on DCP-S2): A's clock IS advanced — the verifier owns it (`ScenarioVerification.cs:1585-1589`, `Advance` on the input world); the encoders read A's (`ScriptedStation.cs:104`, `ReplicaFeeds.cs:57`), the merge reads S's (`DeviceTickSystem.cs:64-68`). ⛔ The defect: DCP-5's fixed paused step is set on the INPUT world only (`:1587`) ⇒ on A, S's merge falls back to the wall delta in pause and `tr-device-replica-drop`'s paused-frame-150 row fails, deterministically. ⇒ TI-1 sets the fixed step on EVERY device clock of the verify run (A and S) |
| **TI-2** | layers ①②, §7.1, §7.2 as designed above (R-1…R-13) | ui | ✅ BUILT (CE-1994) — §9, §10 |
| **TI-3** | **input record / replay**: `InjectedInput` records every applied event per frame (hardware and injected — it is the one place that sees both) to a file on request (`POST /ui/input/record {start|stop}`); `POST /ui/input/replay {file}` queues it back frame by frame. A bug report attaches the file. ⚠ Best effort: the sim is real time in a person's run, so a replay reproduces the INPUT, not the outcome — when the outcome matters, the bug becomes a TI-4 scenario | ui | after TI-2; ui designs the file format (UML here) |
| **TI-4** | **`ui:` do-row** in `checks.json`: `{"do":"ui","hud":"POWER"}` · `{"do":"ui","key":"B"}` · `{"do":"ui","imgui":"Properties/Apply"}` — calls layer ①②'s service; a scenario carrying one is marked `"windowed": true` and runs in the windowed (xvfb) verify run; headless ⇒ the row REFUSES (never a silent skip) | ui (cross-lane edit of `DESIGN_Scenario_Regression.md` §3 grammar, said) | after TI-2 |
| **TI-5** | `dv-hud-click`: a windowed scenario — possess Observer, `ui: hud POWER`, expect the designator ON — the regression that would have caught CE-1993 through the WHOLE path (hit test included); red-proved by reverting the CE-1993 registration | ui | with TI-4 |

**AS BUILT (TI-1, CE-4778, `1e8cd04edc`, coordinator `2026-12-01`).** The measurement switch is gone. `DebugApiService.InputWorld` = `PresentationWorld ?? _editorWorld ?? _dispatcher?.World` (`DebugApiService.cs:~1178`) and the scripted stations' world is `ScriptedWorld()` = `PresentationWorld ?? _world` (`DebugApiService.Panels.cs:160,174`): A on a composed run (`PresentationWorld` is set only when `Staged`, `EditorSubsystem.cs:2024`), else today's world. ⭐ DCP-5's paused step is ONE process-wide value, `DeviceClock.RunPausedStep` (backend's, set in `ScenarioVerification.Observe`, `:1592`), so it reaches the clock of EVERY world, A and S alike; my interim `IVerifyWorld.SimWorld` / `EditorVerifyWorld.SimWorld` / `DebugApiService.SimWorld` (per-world setter) were removed as dead at the merge (ruling 9; the tests take S from `NodeForTest.World`). Without the step on S's clock the merge kept the wall step and `tr-device-replica-drop` failed deterministically. **Rails:** `ScenarioChecksTests.TI1_TheRunsPausedStep_ReachesBothWorldsClocks` (red-proved: the `RunPausedStep` assignment in `Observe` removed) · `TheTrainingSeatsTests.TestInput_EntersTheWorldAPersonsDoes` (composed ⇒ `InputWorld` and the scripted world are A, not S, and A's bus knows `DeviceInputEvent`; red-proved with `HROT_THREADED_KERNEL=3`: `InputWorld` pointed back at S). **Sweep** (82 dv-/tr- scenarios with checks, `JOBS=3`): all pass as at the base except `dv-lock-lost` (fails at the base too, no golden). **17 goldens re-recorded**, each the one-tick (1/60 s) shift or its knock-on — `firedAt` / verdict times +1 tick, drone and posture positions one tick later, `dv-rws-remote` truck health 140→170 (a tick fewer rounds in); in-place edits (25–81 lines each, equal +/−, except drone-jammed +6, rws-mg +5, rws-modes +5, view-cycle −1: an extra component hash line): dv-drone-battery-out, -fly, -jammed, -paused, dv-lock-fire, dv-nolink-fixed, dv-retarget-in-flight, dv-rws-lock, -mg, -modes, -point, -remote, -two-guns, -unlocked, dv-steer-paused, dv-steer-unsteered, dv-view-cycle. **Not re-recorded, differ at the base too** (`blasts: 1 difference` row, same at `e1dede9f50` with the old path): dv-ltd-guided-bomb, dv-sight-procedure, dv-steer-in-flight, dv-steer-manual, dv-steer-view-toggle. **CE-1993 through the scenario path:** registration at `HrotSharedComponentRegistry.cs:240` reverted ⇒ 7 of 8 device scenarios FAIL (all but `tr-checkin-spawn`, which presses nothing); restored.

### 8.2 ⛔ SUPERSEDED by §8.1a — input during a REVIEW *(backend, `2026-12-29`; CE-3907; its cause and lean were overturned by ui's measurement below — the input is not lost, the hearing state is forgotten at the return. Backend's revised lean: a review does not move the device clock — tracker CE-3907)*

Test input enters world A (`InputWorld`, this section's rule) and the A→S hop carries it. ⛔ While a `checks.review` shows the RECORDING in A (CE-6513), the
scripted stations keep encoding into A each frame (`ScenarioVerification.cs:2708`) but A is not feeding the live sim ⇒ a device's `DeviceInputBinding` falls from
`Script` to `Virtual` when its heal window expires, and the reviewed run records a different binding than the straight run. ⭐ Lean: hold test input (and a
person's station) while a review shows A — buffered, or the review keeps the A→S input hop live — decided with ui (owner of the review); ⛔ never by sending
the station to S (that skips A's bus, the CE-1993 trap this section closed).

✅ Fixed `2026-12-29` (CE-3907, see §8.1a): the device clock is held through a review.

### 8.1a Measured — the gap is NOT lost input; the hearing state is forgotten on the return *(ui, `2026-12-29`; CE-6671 / CE-3907)*

✅ **FIXED at the cause `2026-12-29` (backend, CE-3907):** a review no longer moves the device clock ([DCP-8](designs/devices/DESIGN_Device_Clock_And_Pause.md)) ⇒ nothing is forgotten on the return. The H5 "not carried" exemption below is ui's to remove.

⛔ SUPERSEDES the cause given above (input encoded into A during the review) **for the headless editor tier**, the only one measured. Repro: T76's `checks.json` plus
`"review": {"at": 12.3}` (a temporary copy, temporary log lines, both removed).

| measured | |
|---|---|
| the review lasts ~1.1 s wall (`[Review] entered` → `returned to the live point`) | the encoder published **nothing** in it — there is no input to hold |
| at the return, `DeviceTickSystem.cs:71`: the device clock went backwards ⇒ `Merge.ForgetAll()` | logged 40 ms after `returned to the live point` |
| the first differing H5 snapshot is the return instant (t = 12.0167 s): `DeviceInputBinding` `Script`/`Heard 1` → `Virtual`/`0` | it stays so until the source's next heal (≤ 1 s wall) |

⇒ A hold buffer changes nothing here (built, measured: the same H5 diff; then removed).

**DECIDED and BUILT *(coordinator + ui, `2026-12-29`; CE-6671)*:**

| what | as built |
|---|---|
| the hearing state across a review | ⭐ backend (CE-3907, `87578261d9`; [Device Clock and Pause](designs/devices/DESIGN_Device_Clock_And_Pause.md) DCP-8): the device clock HOLDS while a review shows a recording and until the live point stands, so the merge no longer forgets |
| `DeviceInputBinding` in H5 | **carried and compared** again. ⛔ SUPERSEDED: ui's exemption `ScenarioGolden.DerivedReadings` (decided, built and then removed the same day) |
| the device behaviour restarting on the return (`InstanceId` 2 → 3) | real: ui's CE-6672 `RestartIfReconfigured` compared `DeviceParams` by REFERENCE and a restore gives a new, equal record ⇒ compared by VALUE now |
| measured after | the T76 + `checks.review` repro: `return exact` with the binding compared. ⚠ `after different` stays: the trainee bodies' `SopState` / `RecentSenses` two ticks off — behaviors traced it to the asynchronous EQS module's harvest landing later BEFORE the review (CE-2623, backend's scheduling) |

## 9. AS BUILT — TI-2 (ui, `2026-11-30`) *(supersedes §2's class picture and §6 R-5 / R-6 / R-8 where they differ)*

```mermaid
classDiagram
  direction LR
  class IWindowHardware { <<NEW, GizmoMap.Presentation>> levels · edges · the key and char QUEUES · mouse · wheel }
  class RaylibHardware { <<NEW>> THE one reader of raylib's keyboard / mouse }
  class InputFrame { <<NEW>> BeginFrame() · Enqueue / PressKey / HoldKey / Click / Type · IsKeyDown… · GetKeyPressed (one cursor) · KeysPressedThisFrame · LastApplied }
  class WindowInput { <<NEW, static>> Current : InputFrame — one per process · BeginFrame() · raylib-named reads }
  class ImGuiInput { <<NEW>> Begin() — rlImGui's NewFrame + FrameEvents, reading WindowInput }
  class ImGuiElements { <<NEW>> Resolve(path) · Activate(path) · Focus(window) — cimgui internals }
  class RaylibInputProvider { <<existing>> now reads WindowInput }
  class HudInput { <<NEW, Hrot.Presentation>> List · Click · Key — by element name }
  class MapViewModeLayer { <<existing>> + Possession (found via ViewControl) }
  class DebugApiService { <<existing, partial UiInput>> /ui/input · /ui/hud · /ui/imgui }
  RaylibHardware ..|> IWindowHardware
  InputFrame o-- IWindowHardware
  WindowInput --> InputFrame
  RaylibInputProvider --> WindowInput
  ImGuiInput --> WindowInput
  HudInput --> InputFrame : Click / Key inject
  DebugApiService --> HudInput
  DebugApiService --> ImGuiElements
  DebugApiService --> MapViewModeLayer : the station
```
*What the picture shows that §2 did not:* the injection is NOT a decorator over the provider — it sits BELOW every reader, in the lowest raylib + ImGui assembly
(`GizmoMap.Presentation`, beside `ImGuiRenderer`), because ImGui's feed and the gizmo layer live there or below `Fdp.Presentation`, where a provider decorator
could not reach. ⇒ every provider instance (the editor's, the Player's, the `MapCanvas` fallback, the Replay Browser's per-frame one) reads the SAME frame BY
CONSTRUCTION — no factory needed, R-5 answered more strongly than planned.

| design | as built | why |
|---|---|---|
| §2 / U-1: an `InjectedInput` decorator, one factory | ⭐ `InputFrame` under `WindowInput` (static, one per process); `RaylibInputProvider` reads it | the decorator could not reach ImGui (R-3) or `DebugGizmoLayer` (22 direct reads) — both below `Fdp.Presentation` |
| R-4: route every direct reader | ✅ 41 reads in 8 files retargeted to `WindowInput` (raylib's names, same signatures); the rail `NoProductSource_ReadsRaylibsKeyboardOrMouse_ExceptThroughTheOneInputFrame` scans `Hrot/`, `FDP/Engine`, `FDP/Toolkits`, `GizmoMap.Presentation`; ⚠ allowed: the Windows click latch's 3 button reads (it compensates the HARDWARE before the frame); demos / examples / Stride are not the product | user: *"nothing should read keyboard and mouse directly"* |
| R-3: ImGui reads the wrapped input | ✅ `ImGuiInput.Begin` replaces `rlImGui.Begin` in all 5 loops (ClusterRunner, `FdpApplication`, the Player, the GizmoMap viewer, the frame-rail session); keys sent as LEVEL changes (a sub-frame tap goes down then up — rlImGui's press-queue / released pair left it stuck) | one input for the map and every panel; WantCaptureMouse judged where an injected click aims (R-2) |
| R-6: every provider member | ✅ by construction: the provider's members all read the frame; `MouseDelta` = hardware + the injected move; `GetKeyPressed` pops ONE shared cursor over the frame's snapshot (raylib's semantics — two consumers still share the queue, as before); ImGui reads the snapshot without popping | — |
| R-8: one `BeginFrame` per process frame | ✅ at each loop's top, beside the click latch | — |
| U-2: a click = move, down, up | ✅ move at frame n, button down n+1, up n+2 — ImGui's capture (a frame behind) has seen the pointer there before the press | measured in `AClick_MovesFirst_…` |
| R-1 `/ui` UI-side | ✅ `DebugApiRouteSides.UiPrefixes` + the rail `DebugApiRouteSidesTests` (it did not exist, though the class doc named it) | — |
| R-2: 409 "occluded by a panel" BEFORE the click | ⚠ NOT a pre-check — ImGui's window rectangles are not reachable through the public API. ⭐ Post hoc: `/ui/hud/click` answers `clicksBefore`; `GET /ui/hud`'s `clicks` rises only when the press hit a chip (a press ImGui captured does not) | said in `/help` |
| R-9: a job timeout ⇒ 503 | ⚠ NOT built — headless answers 501 (`WindowInput.Running`); a MINIMISED window may still stall a UI-queue job | open, filed with the next rows |
| R-10: the keymap's chord | ✅ `HudInput.Key` presses the chord bound to the element's action (modifiers held around it); a mouse / pad binding ⇒ 409; the click uses the button bound to Fire | — |
| R-11: the station's own view size | ✅ `VirtualPanelAdapter.LastViewSize` (the viewport the last bound frame hit-tested at); the route refuses until one bound frame drew the HUD | — |
| §7.1 the injected-click marker | ⚠ NOT built | follow-up |
| §7.2 option A — measured | ✅ in a real (headless) ImGui context: activation WITHOUT `NavEnableKeyboard`, a child window's seed (`"%s/%s_%08X"`), `##` / `###` labels, an integer `PushID` (`#3`), a checkbox — 6 rails green | the design's three "measure before building" rows are settled |

**Rails (all green):** `WindowInputTests` (9: press / click / merge / position rule / queues / held-key timeout / delays / 0 B / the direct-read scan) ·
`ImGuiElementsTests` (6) · `PossessionStationTests.CE1994_AHudButtonByName_…` (U-R2: list, click POWER → the switch ON through the station's own hit test,
key RANGE → the press, every refusal) · `DebugApiRouteSidesTests` · the existing `PossessionStationTests` (110 in the class run, unchanged).

### 9.1 The live check (U-R4), `2026-11-30` — what a real hidden-window editor taught *(dv-ltd-procedure, Preview, the threaded default; serial re-run agrees)*

| step | result | the finding |
|---|---|---|
| `GET /ui/input` in a hidden window | ✅ frames advance, events apply (`HiddenWindow … hidden=True`) | layer ① works with no OS window |
| `POST /entities/1000/possess`, then `/ui/hud` | ✅ 409 *"No device is bound — press B"* | refusals name the next step |
| `/ui/input {key:B}` | ⛔ no effect — then ✅ after an injected click on the map | ⚠ an HTTP possess does not give the map the KEYBOARD (a person's click does, `KeyboardFocus.MapHasKeyboard`) — an agent clicks the map first |
| `/ui/hud` | ✅ the designator's POWER · LASE · CODE · RANGE, by name, with hotkeys and states | layer ② lists from the real kept frame |
| `/ui/hud/click {POWER}` | ⛔ `clicks` stays 0 | ⭐ the chip sits at y ≈ 1023 of a 2200 × 1200 window, UNDER a docked ImGui panel ⇒ the map skips input while the pointer is there (R-2 measured live) — the HOTKEY failed too while the injected pointer stayed parked on the chip |
| `/ui/input {move: map centre, key:P}` | ✅ `hotkeyPresses` 1 — ⛔ the device never got it (`eventsPublished` 0) | ⭐⭐ NOT a product bug: an HTTP possess MARKS the unit HTTP-controlled (`HttpControlledUnits`, CE-1464) and the station then sends NO device frames by design. ⇒ the live check must possess through the UI, as a person (the map's context menu "Possess (FPS)") |
| possess through the context menu | ⏳ not reached: the follow camera reports FPS (no menu on right-click), and option A cannot find the menu item without its popup's ID path | ⇒ two gaps for the next slice: **a frame capture route** (an agent drives the UI blind otherwise) and **the map menu's popup path in `/help`** |

⭐ Diagnostics added for this: `GET /ui/hud` → `encoder.eventsPublished` / `droppedUnregistered`, `worlds.shownIsInput` / `shownKnowsDeviceInput` / `inputKnowsDeviceInput` / `staged` — they located the stop in one run.

## 10. The machine-readable menu and the covered-by-panel answer (user `2026-11-30`: *"approved, go ahead without the frame capture"*)

🔒 **User, verbatim:** *"image recognition is ok for bug fix but can not run without AI agent so it can not be used for regression test"* ⇒ ⭐ every UI fact an agent or a
regression row needs is STRUCTURED state, never a picture.

| built | what | rail |
|---|---|---|
| ✅ `ImGuiElements.WindowAt(point)` / `PanelOver(point)` | the ImGui window ImGui itself hovers at a point (`FindHoveredWindowEx`), by name; the dock-space host (`##DockSpace`, the map's central node) is not a panel | `TheWindowAtAPoint_IsNamed_…` (the `Name` offset measured) |
| ✅ `/ui/hud/click` refuses a covered chip | 409 *"'POWER' is covered by the panel '…'"* — measured live as the silent failure of §9.1 | — |
| ✅ `GET /ui/input` → `imgui: {wantCaptureMouse, wantCaptureKeyboard, windowAtPointer, panelOverPointer}` | what ImGui makes of the pointer | — |
| ✅ `ContextMenuAdapter.IsOpen` / `OpenItems` | the map menu's leaf items as DRAWN (label, action id, enabled, rectangle) | `TheMapMenu_ListsItsDrawnItems_AndAClickAtAnItemsCentreFiresIt` |
| ✅ `POST /ui/map/menu {unit}` · `GET /ui/map/menu` · `POST /ui/map/menu/choose {item}` | right-click the unit at its screen point (refused when off view or under a panel), list, click the item's centre | — |

### 10.1 Live, `2026-11-30` — measured

| step | result |
|---|---|
| `POST /ui/map/menu {unit:1000}` in 2-D | ✅ 409 *"Unit 1000 is under the panel 'Message Log###fdp_message_log/…'"* — the cover answer, live |
| a wheel zoom-out about the map centre (injected), then the menu | ✅ a menu OPENED and was listed — ⛔ the GROUND menu ("Measurement Tool"): the right-click did not land on the unit |
| ⚠ the cause, partly measured | `ViewReader.InView`'s 2-D screen point FLIPS Y (`(hi.Y − p.Y)`), while the rectangle it uses comes from raylib's 2-D camera, which does not flip (`MapStatsOverlay`: `(screen − Offset) / Zoom + Target`). ⛔ But a right-click at the UNFLIPPED point opened nothing and a left-click there selected nothing — so the unit's pick point is not proven either way |
| ⏳ next | project the unit through the map's OWN camera (the view switch's 2-D / 3-D camera — what the map draws with) and confirm by a SELECTION (`GET /view` selection), never by a picture; then the faithful check: menu → "Possess (FPS)" → B → POWER |

### 10.2 The faithful live check — ✅ the HUD powers the device (`2026-11-30`)

| step | result |
|---|---|
| `POST /ui/map/menu/choose {unit:1000, item:"Possess (FPS)"}` — Observer's own menu, its action fired as the popup's click fires it (`DebugGizmoLayer.InvokeMenuAction`, the ONE path both use) | ✅ possessed, mode FPS — ⭐ NOT HTTP-marked (the menu's `Orders().Possess`) |
| an injected click on the map, then `{key:B}` | ✅ the designator bound; `/ui/hud` lists POWER Normal, LASE / CODE / RANGE Disabled |
| `/ui/hud/click {POWER}` | ✅ refused, named: *"covered by the panel 'Message Log###fdp_message_log/…'"* — the chip is at (1204, 1023), under the docked log in this layout |
| `/ui/hud/key {POWER}` (pointer over the map) | ✅ `hotkeyPresses` 1, `encoder.eventsPublished` 13 → the device's `DeviceInput` exists → LASE / CODE / RANGE **Normal**: ⭐⭐ **the designator POWERED UP from the HUD on the threaded editor — CE-1993's fix holds live** |
| closing the Message Log by `/ui/imgui/activate {path:".../#CLOSE"}` | ⛔ no effect — a DOCKED window's close button is its dock TAB's, another id (option A's stated limit) ⇒ the HUD CLICK path was not exercised live in this layout; its hit test is the U-R2 rail |

⚠ `CE-1998` — an injected click on a unit in the 2-D map picks nothing (filed; the menu route's `{unit, item}` form fires the unit's own action instead).


## 11. AS BUILT — TI-4 (the `ui` do-row, `CE-1996`) and TI-5 (`dv-hud-click`, `CE-1997`) *(ui, `2026-11-30`)*

```mermaid
sequenceDiagram
  participant R as scenario-regression.sh
  participant E as windowed editor (xvfb, HROT_HIDDEN_WINDOW=1)
  participant V as ScenarioVerification (the UI frame — DirectorPack.Tick)
  participant W as EditorVerifyWorld.Ui
  participant D as DebugApiService.RunUiAction
  participant F as InputFrame → the map → the station → the encoder → A→S
  R->>R: split the list: checks "windowed": true ⇒ the windowed run, the rest headless
  R->>E: --mode editor --verify <windowed set> --verify-out $OUT/windowed
  E->>V: ApplyDue(rel): a ui row is due
  V->>W: Ui(row, unit by name)
  W->>D: the SAME handlers the /ui routes call (hud · hudKey · key · click · menu · imgui)
  D->>F: injected input / the unit menu's action (pointer put on the map, the map given the keyboard)
  D-->>V: null, or the refusal ⇒ a PROBLEM in the verdict (never a skip)
```
*What the picture shows that prose hid:* a `ui` row is the agent's route, run by the verifier on the UI frame — one implementation for the agent, the
scenario and (later) the replay; a headless host REFUSES the row through `IVerifyWorld.Ui`'s default.

| built | file |
|---|---|
| grammar: `{"ui": {"hud" \| "hudKey" \| "key" \| "imgui": name}}` (⭐ `imgui` also takes `"type": text, "enter": bool` — typing into the field, via `TypeImGui`) · `{"ui": {"click": {x, y}}}` · `{"ui": {"menu": {who, item}}}`; top-level `"windowed": true`, REQUIRED with a ui row | `ScenarioChecks.cs` (`UiAction`, `UiActionOf`, `Windowed`) |
| the verifier applies it on the UI frame; a menu row's unit resolved by name; a refusal is a problem | `ScenarioVerification.ApplyUi`, `IVerifyWorld.Ui` (default: *"this host draws no UI (headless)"*) |
| the editor runs it through the `/ui` handlers | `EditorVerifyWorld.Ui` → `DebugApiService.RunUiAction` |
| the regression script routes `windowed` scenarios to a windowed editor under xvfb (`$OUT/windowed`) | `scripts/scenario-regression.sh` |
| `dv-hud-click` — the designator through the real UI: menu possess, B, the HUD's POWER and CODE hotkeys; 3 expect rows + golden | `scripts/gen-devices-scenarios.py` → `scenarios/demos/devices/dv-hud-click/` |

| measured, on the way | the fix |
|---|---|
| a ui row's empty `Who` was asked of the cast (*"no unit named ''"*) | only a `menu` row names a unit (`ScenarioChecks.Names`) — asserted by the rail |
| B never bound the device in the verify run: the pointer sat at (0, 0) over the menu bar, ImGui owned the mouse, the map skipped its WHOLE input pipeline — keys included | the `{unit, item}` menu choice puts the pointer where the person's right-click would be (the unit's screen point, else the map's centre) and gives the map the keyboard |
| ⭐⭐ **the red-proof did not go red**: with CE-1993's registrations removed `dv-hud-click` still passed | `ScriptedStationsCreated()` yielded station 1 UNCONDITIONALLY ⇒ every verify run framed a scripted station 1 — the map station's own id — whose flush put device input on S, and the pulled packets gave A the stream: **the harness repaired CE-1993 by itself**. ⇒ station 1 is framed only once a row created it (`DebugApiService.Panels.cs`, cross-lane) |
| a windowed threaded verify run crashed once (`QueryCandidateIndex.Build`, `IndexOutOfRange`) | ⚠ `ScriptedStation.Frame` reads S from the UI thread while the sim worker writes it — pre-existing; filed `CE-6507`; TI-1 (the scripted stations onto A) removes it |
| the HUD's CLICK is not used | the docked Message Log covers the chips' bottom row in the verify window (§10.2) — a covered chip is refused, never clicked |

**Rails:** `ScenarioChecksTests.CE1996_AUiRow_…` (every kind parses, `windowed` required, the host call by name, headless refuses every row, every mistake named) ·
`dv-hud-click` in the windowed run: PASS ×4, `GOLDEN same` ×2 (deterministic).

## 12. TI-3 — input record and replay *(✅ BUILT `2026-11-30` — the four leans APPROVED (user: "approved, build TI-3 with your leans"); as built §12.1; `CE-1995`)*

🔒 **User, `2026-11-30`:** *"recording and replay of input likely needs small design, please present it"* · the handoff: *"bug hunting: a person's session reproduced
… best effort: it reproduces the INPUT, not a real-time run's outcome"*.

⭐ **The proven solution for the problem class:** an input journal (*"record the inputs, re-feed them"* — game engines' demo / replay files, test-automation
macro recorders). It is deterministic only when the program is (lock-step games); a real-time simulation is NOT ⇒ ⭐ we adopt the journal and its file, and
⛔ reject the promise of an identical outcome (*why*: the sim runs on its own clock in a person's run; frames and ticks do not line up from run to run).

```mermaid
classDiagram
  direction LR
  class InputFrame { <<existing, TI-2>> BeginFrame() · Enqueue() · the one place that sees hardware AND injected }
  class InputJournal { <<NEW>> a preallocated ring of JournalEvent · Begin(header) · Note(frame, event) · Snapshot() }
  class JournalEvent { <<NEW record struct>> Frame · Seconds · Kind (keyDown/Up, buttonDown/Up, move, wheel, char) · Code · X · Y · Source (person / injected) }
  class JournalFile { <<NEW>> Write(path, header, events) · Read(path) — JSON Lines }
  class JournalReplay { <<NEW>> Feed(InputFrame, frame) — each due frame's events as injected events }
  class UiInputService { <<existing>> POST /ui/input/record · POST /ui/input/replay · GET /ui/input }
  InputFrame --> InputJournal : notes every APPLIED event (hardware edges and injected)
  InputFrame --> JournalReplay : at BeginFrame, before the hardware read
  JournalReplay --> InputFrame : Enqueue (the TI-2 path)
  UiInputService --> InputJournal
  UiInputService --> JournalFile
  UiInputService --> JournalReplay
```
*What the picture shows:* the journal hangs off the ONE input frame — nothing else is recorded and nothing else replays; a replay is injected input (§7.1:
in parallel with a person).

```mermaid
sequenceDiagram
  participant P as a person / an agent
  participant F as InputFrame
  participant J as InputJournal (ring)
  participant S as UiInputService
  P->>F: hardware edges · /ui events
  F->>J: Note(frame, event) — only while recording (or always, lean ④)
  P->>S: POST /ui/input/record {stop} (or {dump})
  S->>J: Snapshot()
  S-->>P: {path, frames, events, seconds} — a .jsonl file a bug report attaches
  P->>S: POST /ui/input/replay {path}
  S->>F: JournalReplay armed (refused if the window size differs, lean ③)
  loop each UI frame
    F->>F: BeginFrame: the replay's due events → Enqueue → applied as injected
  end
```

**The file** — JSON Lines, readable and diffable:
```
{"journal":1,"startedUtc":"…","scenario":"demos/devices/dv-ltd-procedure","viewport":[2200,1200],"simTime":4.52,"threaded":true}
{"f":12,"t":0.200,"e":[["move",1100,600],["down",0]]}
{"f":13,"t":0.217,"e":[["up",0],["key",66]]}
```

| # | decision | ⭐ lean | rejected — one line |
|---|---|---|---|
| ① | **the timing basis of a replay** | ⭐ **UI frames** (frame offsets from the start; the seconds kept for reading) — the same unit TI-2's injection uses, so a click's move / press / release stay a frame apart | wall-clock: two frames' events can collapse into one when the replay runs faster · sim time: the UI has no sim clock while paused, and a person's input is not paced by it |
| ② | **the person's hardware during a replay** | ⭐ **merged, as every injection (§7.1)**; an option `exclusive: true` mutes the hardware for the replay | always muted: a person cannot stop a runaway replay with the mouse |
| ③ | **a different window size** | ⭐ **refused** (409, both sizes named) unless `force: true` | scaling the coordinates: the docked panels do not scale, so a scaled click lands on a different widget |
| ④ | **a "flight recorder"** — the journal ALWAYS on, the last N minutes in a preallocated ring, dumped on request (`POST /ui/input/record {dump: true}`, later a *Help ▸ Save input for a bug report* item) | ⭐ **yes, 2 minutes** — a bug is noticed AFTER it happens; 0 B per frame (a preallocated ring of structs) | record only on demand: the input that caused the bug is already gone when the person thinks to press record |

| ⚠ what it is not | |
|---|---|
| ⛔ an outcome replay | the sim's own recording (`.fdp`, the Replay Browser) reproduces the WORLD; this reproduces the HANDS. A bug whose outcome matters becomes a TI-4 scenario (`ui` rows) |
| ⛔ a scenario generator | turning a journal into `ui` rows (by name: the HUD element, the menu item) is a later step — the journal holds pixels and keys |

**Rails (when built):** record N frames of fake hardware + injected events → the file round-trips; replay it → the applied log is IDENTICAL frame for frame
(the handoff's acceptance); a window-size mismatch refused; the ring's steady frame allocates 0 B; recording off ⇒ no journal work.

### 12.1 AS BUILT — TI-3 (`2026-11-30`)

🔒 **User:** *"approved, build TI-3 with your leans; i assume Always-on 'flight recorder' is the player input json recorder, not the one for recording HROT ecs repo"* —
⭐ yes: the journal holds the PLAYER'S INPUT only; the world stays the `.fdp` recorder's.

| piece | file | note |
|---|---|---|
| `InputJournal` — the always-on ring (32 768 events, the last 120 s on dump) + a session list | `GizmoMap.Presentation/Input/InputJournal.cs` | built by `WindowInput.Current` for every window process |
| the person's edges journaled in `InputFrame.BeginFrame` (`NoteHardware`): keys from raylib's queue and their releases (only keys seen down are asked), buttons 0–2, the pointer's moves, the wheel, characters; every injected event in `Apply` | `InputFrame.cs` | 0 B per frame (rail) |
| `JournalFile` — JSON Lines (header + one line per frame with input), invariant numbers; `ViewportRefusal` | `InputJournal.cs` | as §12's sample |
| `JournalReplay` — paced by frames, fed at the frame start BEFORE the pending events; `Exclusive` mutes the hardware (`!_muted && …` on every read; the queues drained, not heard) | `InputJournal.cs`, `InputFrame.cs` | one delegate made once — no per-frame allocation |
| `POST /ui/input/record {action: start \| stop \| dump, path?, seconds?}` · `POST /ui/input/replay {path, exclusive?, force?}` / `{stop: true}` · `GET /ui/input`'s `journal` | `DebugApiService.UiInput.cs`, `/help` | default path `<temp>/hrot-input/input-<UTC>.jsonl`; the header names the scenario and the window size |

**Rails:** `InputJournalTests` (5, red-proved: the person's edges, the session → file → replay applies the same events FROM THE FRAME IT WAS ARMED — a
uniformly late replay is red, found by red-proving a weaker first form —, the window size, exclusive, 0 B). **Live** (hidden-window editor): dump,
a session of B + a click + text written and replayed at the same frame offsets (0, 1, 3, 4, 5, 6, 6), a smaller window's journal refused.
⚠ Person events cannot be exercised live in a hidden window (no hardware) — the rail's fake hardware covers them.

**TI-1 follow-up — the five more goldens (`2026-12-01`, measured at `9dc158fdc4`; settled).** `dv-ltd-guided-bomb`, `dv-sight-procedure`, `dv-steer-in-flight`, `dv-steer-manual`, `dv-steer-view-toggle` each differ by TWO independent things. ① **Environmental, not code:** every one shows `blasts: 1 difference` (a blast/burst position one float step off — `-76.560455` vs `-76.56046`, `1.002695` vs `1.0026953` — and the `GuidedFlight` / component hashes with it). It is ALSO there at backend's pre-TI-1 `4b8b0101f0` (built in a clean worktree: 5 of 5 `GOLDEN different`, `blasts: 1 difference` and nothing else) and at `e35be54f26`, and backend's machine reproduces the goldens: the same code gives a 1-ulp different missile on this VM's CPU. ② **TI-1's one tick (4 of 5):** `dv-sight-procedure`, `dv-steer-in-flight`, `dv-steer-manual` (`firedAt` 2.5833 → 2.6, 41.0833 → 41.1), `dv-steer-view-toggle` also show the shot `firedAt` + 1 tick (and a gunner aim point at t=4 / 13 s, the knock-on). `dv-ltd-guided-bomb` shows ① only. ⛔ NOT re-captured here: a capture on this VM would bake its float noise into goldens that match on backend's machine (and a hand edit cannot move the hashes). ⭐ Owner: backend re-captures the four with the tick on the machine that reproduces the goldens; `dv-ltd-guided-bomb` needs nothing from TI-1.
## 13. AS BUILT — the DRAG and the held button *(coordinator, `2026-12-13`, CE-4960; user: "if there is something you can't do as the human could … feel free to extend the control")*

| built | file |
|---|---|
| `InputFrame.Drag(from, to, button, steps)` — the move to the start, the button down, `steps` moves one frame apart, the button up; returns the frames it spans | `GizmoMap.Presentation/Input/InputFrame.cs` |
| `POST /ui/input` takes `{drag:{from:{x,y}, to:{x,y}, button?, steps?}}`, `{buttonDown:n}`, `{buttonUp:n}`; in `events` the next event waits the drag's span | `DebugApiService.UiInput.cs`, `DebugApiRouteDocs.cs` |

⭐ It closes what the tutorial walk could not do (Lifecycle Review §2.9: the ORBAT drop, a plan marker, a gizmo handle). Rail: `WindowInputTests.CE4960_ADrag_*`.

## ✅ A PICKER GIZMO IS completed by an injected `mapClick` *(measured `2026-12-26` at `8e1f9fb891`, CE-18036 closed)*

⭐ A unit pick (Device form ▸ *Controls 1* ▸ *Pick on the map*) and a location pick (*Move ▸ Pick Map*) both complete and are saved. The steps marked ⏸ for this in T10b / T26 / T27 can be walked.
⭐⭐ **The walker is in the repo now: `scripts/ui_walk.py`** (pose, map menu, picker in both layouts, ORBAT, tabs, fields, tasks, picks, save). ⛔ Extend it; do not write another in a scratchpad — the last one died with its container.
⭐ **`pose` checks the ZOOM too**: a scenario load re-frames the map after the pose, and at 1 px per metre a right-click finds nothing. ⭐ **An aircraft is placed in the AIR by a plain click; Shift+click parks it** (Map Interaction Q3).

### ⛔ HISTORY — the section as written `2026-12-25`, superseded by the above

📐 **The measurement.** A form's *Pick Map* calls `CanvasMapPickAdapter.PickLocalAsync` → `_pickers.RunPickAsync(ScenarioToolIds.PickLocation,
FdpLocationPickerGizmo.WithHeight(onPicked …))`. With a log on both callbacks: pressing the button prints **`location pick ARMED`**, and then
**neither `onPicked` NOR `onCancelled` ever fires** for a `POST /ui/input {"mapClick":…}`. ⇒ the pick waits for ever.

| ⭐ what this costs a walk | |
|---|---|
| ⛔ a field whose value is PICKED ON THE MAP cannot be set | the order still commits — `TaskCount` reaches 1 — but with **`behaviorParams {}`** ⇒ ⚠ **check the SAVED params, never `TaskCount`** |
| ⭐ what DOES work from injected input | the map's right-click **menu** (`POST /ui/map/menu {unit}` + `GET` + `choose`), a gizmo **drag** (`mapDrag`), every button and combo with a published rectangle |
| ⭐ a walk's options today | mark the step ⏸ and go on; or author the value another way (a route's waypoint `Hold`, a typed field, a scenario built from a model) |

⭐⭐ **A person is unaffected** — the gizmo arms and a real click presumably completes it. ⚠ **NOT proven here**: this session cannot click by hand.
⇒ ⭐ the fix, when someone wants walks to cover picking: let injected input reach a picker gizmo, or give the debug API a route that resolves a
pending pick directly (`POST /ui/map/pick {at}`), which would be the cheaper of the two.

## ⭐⭐⭐ POINTING THE 2-D CAMERA — **a click outside the view lands NOWHERE, and every picker then lies** *(measured `2026-12-25`)*

⛔⛔ **The failure mode is badly misleading.** A `POST /ui/input {"mapClick":…}` at a world point the camera does not show does nothing at
all — and the walk then reports *"nothing matched in the picker"* / *"the map-graphic picker did not open"*, which reads as a PICKER fault.
📌 It cost three walks (T10 on `test-town`, T11, T10b on `airfield`) before I recognised it.

| ⭐ the recipe, measured | |
|---|---|
| ⛔ `{"mapView":{"lookAt":[x,y],"distance":d}}` **on the 2-D map does nothing** | it answers *"The map is not in 3-D (a mapView pose needs the 3-D map: a mapView \"3d\" row first, and a few seconds for it to build)"* |
| ⭐⭐ **switch to 3-D, pose, switch back** — the 2-D view INHERITS the pose | `{"mapView":"3d"}` · wait ~12 s · `{"mapView":{"lookAt":[2400,700],"distance":1500}}` · `{"mapView":"2d"}` |
| 📐 measured on `airfield` | before: rect **x 4051..8560** (nowhere near the scenario) ⇒ no menu anywhere. After: **x 1366..5010, y 134..1510**, and `POST /ui/map/menu` at (2400, 700) answers `['Add Entity','Measurement Tool']` |
| ⚠ **it does not survive everything** | a later `scenario/load/edit` or perspective switch can put the camera back — ⇒ **pose AFTER the load, and check `GET /view → rect2D` before the first click** |

⭐⭐ **The habit:** every walk reads `GET /view` first and asserts the build area is inside `rect2D`. ⛔ Never trust a picker's *"nothing matched"*
until that is true.

## ⭐⭐ SEEING THE SCREEN, and the renderer that dies *(measured `2027-01-01`, drone, T119)*

| | |
|---|---|
| ⭐ a picture of what the walk sees | `HROT_HIDDEN_WINDOW=0`, then `import -window root` on the walk's own Xvfb display (its number and `-auth` file are on the Xvfb command line). It answers in one look what a panel's JSON hides: a folded row, a greyed button, a dialog over the map |
| ⛔ the editor exits with *Illegal instruction* as soon as a terrain is drawn | the VM's CPU lacks an instruction Mesa's renderer generates. `GALLIVM_PERF=no_aos_sampling` (set by `ui_walk.launch`) keeps it alive at ~10 fps; `softpipe` runs at 1 fps |

## ⭐⭐⭐ NAMING A TYPE — **`GET /tkb/types/{tkbType}` answers it; guessing does not** *(measured `2026-12-25`)*

⛔⛔ **The picker's top hit is routinely the WRONG VARIANT**, and the walk's own guard is what keeps that from silently building the wrong
scenario. 📌 Caught five times now, each a different shape:

| typed | the picker offered | |
|---|---|---|
| `Recon` | a **Scenario Macro** | placing it spawned an 8-entity training course |
| `UH-60` | **nothing** — a hyphen matches nothing | the name is `UH-60A Black Hawk (doors off)` |
| `Herc` | **nothing**; `130` finds it | the name is `C-130H Hercules` |
| `Swift` | `Swift boat (PCF)` | right family, different label |
| ⭐⭐ `HMMWV` | **`HMMWV (drone jammer)`** | ⛔ a *variant* that silently changes what the scenario teaches |

⭐⭐⭐ **And a name match is NOT enough when a model pins a TKB type.** 📐 Measured: `HMMWV (cabin)` places cleanly and is **tkb 122**, while
the model's HMMWV is **tkb 102** — the walk would have built a different vehicle with every check passing.

| ⭐ the rule | |
|---|---|
| ⭐⭐⭐ **read the model's `TkbIdentity.TkbType`, then ask `GET /tkb/types/{tkbType}` for its NAME** | 📐 `102 → HMMWV (M2, crewed)` · `122 → HMMWV (cabin)` · `143 → AAV7A1 amphibious assault vehicle` |
| ⭐⭐ **verify `chosenName` before placing** *(the guard that caught all five)* | ⛔ never trust the top hit |
| ⭐ **and verify the placed entity's TkbType against the model** | ⛔ the name can match while the TYPE differs |

## ⛔⛔ `search_graph label:"Class"` HIDES structs, fields and static rules — **three misses in one night** *(`2026-12-25`)*

| what I asked | what I concluded | what was actually there |
|---|---|---|
| `.*AirDisplay.*`, `label:"Class"` | **0 results** | `AirDisplayParamsJsonDto` is a **struct** — found by `scripts/find.sh` (graph 1, grep 5) |
| `.*Ford.*|.*WaterDepth.*`, `label:"Class"` | *"fording is emergent, nothing to name"* | ⛔ **backend corrected it**: `Gen.Locomotion.FordingDepthM` / `WaterSpeedMps` / `Tracks` are **FIELDS**, and `WaterCrossing` is a **static rule** |
| `.*Swim.*`, `label:"Class"` | *"swimming is a terrain rule, nothing to order"* | ⛔ **half true**: the gait is, but ENTERING water needs `NavigationIntent.MaySwim` from an order (Swimmers §R3) |

⇒ ⭐⭐⭐ **A `label:"Class"` query answers "which CLASSES exist", never "what governs this".** ⛔ Two of the three became claims in a design before
another lane caught them. ⭐ **Run `scripts/find.sh <topic>` as well** — it runs graph AND grep and prints what each missed — and for anything that
reads like a RULE, look for the owning `DESIGN_*.md` before writing "there is nothing to author".

## ⛔⛔⛔ `rect2D` IS `[minX, minY, maxX, maxY]` — **NOT `[x, y, w, h]`** *(measured `2026-12-25`; it had been read wrong all along)*

📌 **Source of truth:** `Hrot.Editor/DebugApi/DebugApiService.View.cs:40` —
`camera["rect2D"] = new JsonArray(lo.X, lo.Y, hi.X, hi.Y)` where `lo = Rect2DMin`, `hi = Rect2DMax`. ⭐ **Two corners.**

| ⚠ what the wrong reading did | |
|---|---|
| ⛔ **a "covers" test built as `r[0] <= x <= r[0]+r[2]`** silently answers for a DIFFERENT rectangle | 📐 measured: `rect2D [-1334, -860.9, 944.2, 381.7]` contains `(-300, -295)` — ⛔ the w/h reading makes it `x -1334 … -390`, which does not. **The right-click opened the menu anyway**, which is what exposed the error |
| ⛔ **it made every pose loop give up silently** after its tries and carry on with a view it had judged wrong | ⇒ the walk then reports *"no row matched in the picker"* — ⚠ **which looks exactly like a catalogue problem and is not** |
| ⚠ **it mis-attributed real failures** | 📌 T34's three unplaceable entities were read as *"the picker may not offer devices"*; ⭐ the picker was never the problem |

| ⭐ the rule | |
|---|---|
| ⭐⭐⭐ **`covers(x,y)` is `r[0] <= x <= r[2] and r[1] <= y <= r[3]`** | ⛔ never `+ r[2]` / `+ r[3]` |
| ⭐⭐ **print it as `x r[0] … r[2] · y r[1] … r[3]`** | ⛔ a printed range built the other way is wrong by the width |
| ⭐⭐ **an EMPTY map menu after a right-click is the real "the click landed nowhere" signal** | ⭐ it is direct and needs no arithmetic — ⇒ **assert the menu has items**, and only then blame the picker |

### ⭐⭐ The type rule gains a step — **a TKB type's NAME is not always the picker's LABEL** *(measured `2026-12-25`)*

📐 `GET /tkb/types/2002` answers **`InfantrySoldier`** — ⛔ **no such row exists in the picker**, which offers `Rifleman`, `Officer`, `Pilot`,
`Paratrooper`… ⭐ (642 → `Drone station` and 407 → `Recon drone` DO appear verbatim, so this is per-type, not a rule.)

⇒ ⭐⭐⭐ **four steps now:** ① read the model's `TkbType` → ② `GET /tkb/types/{t}` for its name → ③ **confirm that name is in the picker's `listed`**
*(and search by a word that is)* → ④ verify the placed entity's type against the model.
⭐ **`listed` is the thing to read** — measured: `search "drone"` ⇒ `listedCount 54`, **54 of 54 with rectangles**, `rows 0` *(a Grid picker
publishes no `rows`)*.

