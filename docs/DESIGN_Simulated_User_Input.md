<!--STATUS
state: LIVE
build-state: DESIGN (under independent review)
updated: 2026-11-30
current-answer: whole file — §1 the decision, §2 the diagrams, §3 decisions, §4 routes, §5 rails
stale-below: nothing
known-rot: none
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

## 2. Diagrams

```mermaid
classDiagram
  direction LR
  class IInputProvider { <<existing, Fdp.Presentation>> IsKeyPressed · IsKeyDown · IsMouseButtonPressed · MousePosition … }
  class RaylibInputProvider { <<existing>> the hardware }
  class InjectedInput { <<NEW, Fdp.Presentation>> Queue(SyntheticInput) · BeginFrame() · Pending · Applied }
  class SyntheticInput { <<NEW record struct>> Kind · Key · Button · Position · Wheel · Frames }
  class MapCanvas { <<existing>> Input }
  class PossessionStation { <<existing>> BoundDevice · ViewLayer · Driver.Panel }
  class VirtualPanelAdapter { <<existing>> Frame(input, bound, view …) }
  class PanelButtons { <<existing, GizmoMap.Contracts>> Find(kind, element) · CentreOnView · Hit · ToCanvas }
  class UiInputService { <<NEW, Hrot.Editor DebugApi>> Hud() · ClickElement() · KeyElement() · Input() }
  class MainThreadJobQueue { <<existing>> RunOnMainThread (the UI queue when threaded) }
  InjectedInput ..|> IInputProvider
  InjectedInput o-- RaylibInputProvider : wraps
  MapCanvas --> IInputProvider
  PossessionStation --> VirtualPanelAdapter
  VirtualPanelAdapter --> PanelButtons : hit test
  UiInputService --> MainThreadJobQueue : runs on the UI thread
  UiInputService --> PossessionStation : the bound device, the frame
  UiInputService --> PanelButtons : Find · CentreOnView
  UiInputService --> InjectedInput : Queue
```
*What the picture shows that prose hid:* the new pieces sit only at the two ends — a provider decorator and a service. ⭐ Everything between (the station, the panel, the
encoder, the crossing to S) is UNCHANGED and therefore exercised.

```mermaid
sequenceDiagram
  participant H as HTTP thread
  participant Q as MainThreadJobQueue (UI)
  participant U as UiInputService (UI thread)
  participant I as InjectedInput
  participant P as PossessionStation + VirtualPanelAdapter
  participant S as the sim world S
  H->>Q: POST /ui/hud/click {element:"POWER"}
  Q->>U: ClickElement("POWER")
  U->>P: BoundDevice, ViewLayer.ViewFrame(), the view size
  U->>U: name → (kind, index) from the device's type · PanelButtons.Find · CentreOnView
  U->>I: Queue(move to centre · LMB press · LMB release)
  U-->>H: {element, centre, frame:N}  (queued, not yet applied)
  Note over I,P: next UI frame
  I->>P: the frame's input = hardware + the synthetic events
  P->>P: hit test → DevicePanelClick → encoder → Flush on A
  P-->>S: the staging carries A's publish up (threaded) — or the same world
```

```mermaid
graph TD
  ED[Editor: MapCanvas new RaylibInputProvider] -->|wraps| IJ[InjectedInput]
  PL[Player: MapCanvas new RaylibInputProvider] -->|wraps| IJ
  CGF[CGF / SimHost / ReplayBrowser: no input provider] -. none .-> X[no layer ①: their maps take no input]
  API[DebugApiHost routes /ui/*] --> SVC[UiInputService]
  SVC -->|RunOnMainThread, UI side| UI[the UI frame]
  IJ -->|BeginFrame at the frame start| UI
  IMG[ImGui panels: rlImGui reads raylib] -. layer ① feeds ImGuiIO too, U-6 .-> IJ
```
*What the module picture shows:* only the two hosts that build a real provider (editor, Player) can take injected input; the others have no input to inject into —
a route there answers 501 (`NotSupportedHereException`), never a silent success.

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
