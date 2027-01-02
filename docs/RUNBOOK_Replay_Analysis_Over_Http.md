<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the whole file — a procedure. §2 is the recipe, §3 the question → route table, §4 the traps.
stale-below: nothing
known-rot: nothing known
known-conflict: none
related-designs:
  - docs/DESIGN_Replay_Browser_Debug_Http.md — OWNS the replay routes (the feature → route map §2) and the measured AAR session + gaps §8 this runbook was written from
  - docs/RUNBOOK_Cluster_Debugging_Over_Http.md — OWNS starting a process, ports and the HTTP traps; this file assumes a running editor
  - docs/DESIGN_Behaviour_Debugging.md — OWNS behaviour breakpoints (§9) and the brain readout / journal
  - docs/DESIGN_Replay_Time_Axis_And_Review.md — OWNS the sim / wall time axes and the review of a live run
-->

# RUNBOOK — analysing a past run from its RECORDING, over HTTP

⭐ **Why:** in production there will be many recordings and no cheap way to re-run a scenario with the same timing. ⭐ Every live run records
itself; its recording holds **every component of every unit at every frame — including each behaviour's own state**. Reading it over the debug
API answers *"what happened, when, and why"* with `curl` alone: ⛔ no logging added, nothing rebuilt, nothing re-run.

📐 Measured end to end on `s6-traffic-stop` (64 s, 9 880 frames) — [DESIGN_Replay_Browser_Debug_Http §8](DESIGN_Replay_Browser_Debug_Http.md).

```mermaid
graph LR
  L[live run<br/>POST /scenario/load/live] -->|records itself| R[(recording .fdp<br/>every frame)]
  R -->|POST /exercises/keep| K[(kept archive)]
  K -->|POST /replay| P[replay: paused world]
  P --> S[search the whole file<br/>POST /replay/search]
  S -->|a frame| J[jump<br/>POST /replay/seek]
  J --> D[read paused<br/>GET /entities/id · /brain · /journal/history]
  D -->|step / play to a breakpoint| J
```
*The loop an agent runs: search finds the frame, seek jumps there, the readers explain it; step or a breakpoint moves on.*

## 1. Start

```bash
HROT_DEBUG_API_PORT=8131 dotnet Hrot/Runner/Hrot.ClusterRunner/bin/Debug/net8.0/Hrot.ClusterRunner.dll --mode editor --headless &
P=8131; j(){ curl -s --noproxy '*' -H 'Content-Type: application/json' "$@"; echo; }
j http://localhost:$P/help | less          # the served guide — the route reference
```

⚠ Every POST needs a body — `-d '{}'` or `-d ''` (§4).

## 2. The recipe

| step | call | what you get |
|---|---|---|
| ① find the run | `j http://localhost:$P/exercises` | `exerciseId`, scenario, start, length, `source` (`inventory` = the master's own run, `disk` = copied in or archived) |
| ② keep it *(a fresh run only)* | `j -X POST …/exercises/keep -d '{"exerciseId":"<id>"}'` | survives the temp root being cleared |
| ③ ⭐ open it **where it lies** *(the normal way)* | `j -X POST …/replay -d '{"path":"<any checkout>/data/nodes/node-1/exercises/<id>","waitForReady":true}'` | any folder or `.fdp` on this machine, read-only, no copy, nothing written there; the answer names the scenario, when it was recorded and `finished` (false ⇒ still recording: up to its last complete frame) |
| ③b or one of this host's own | `j -X POST …/replay -d '{"exerciseId":"<id>","atSeconds":0,"waitForReady":true}'` | `reached: OperatingReplay`; the world is the recording's, PAUSED |
| ④ who is in it | `j "…/entities?limit=500"` | network id, name, position of every unit |
| ⑤ find WHEN | `j -X POST …/replay/search -d '{"condition":{…},"networkId":N,"limit":20}'` | the frames where a condition holds (~2–3 s over 10 000 frames) |
| ⑥ go there | `j -X POST …/replay/seek -d '{"frame":7105}'` | the world at that frame; `GET /replay/status` → `simSeconds` |
| ⑦ read WHY | `j …/entities/N` · `j …/entities/N/brain` · `j …/entities/N/journal/history` | the state, the decision, the decision history (with frames) |
| ⑧ move | `POST /replay/advance-frames {count}` (n RECORDED frames, each through the armed breakpoints) · `seek {frames:±n}` (a jump) · `seek {next:{entity,component}}` · `POST /sim/play` + a breakpoint | the next moment worth reading |
| ⑨ compare two moments | `POST /diff/capture {entities}` → seek → `POST /diff/compare {baselineId, entities}` | every field that differs, down to a behaviour's own |

## 3. The question → the route

| ⭐ question | ⭐ call |
|---|---|
| when is the driver first cuffed? | `search {"$type":"PropertyMatch","ComponentType":"Custody","PropertyPath":"Restrained","Operator":"Equals","Predicate":{"$type":"Numeric","MinValue":1,"MaxValue":1}}` |
| every frame his task switched | `search {… "ComponentType":"BehaviorState","PropertyPath":"ActiveBehaviorHash","Operator":"Changed" …}` — `Changed` = differs from the frame before |
| every frame a behaviour's OWN field changed | `search {"$type":"BehaviorParam","Behavior":"TrafficStopTalk","PropertyPath":"State.Phase","Operator":"Changed","Predicate":{"$type":"Numeric"}}` — the fields `GET /entities/N` shows under `BrainDiagnostics.BehaviorParameters`; `Slot` names a working-state slot |
| what is he doing, and since when? | `GET /entities/N` → `doing` · `GET /entities/N/brain` → `doing`, `origin`, `sinceSeconds`, contacts, recent journal |
| every decision he made, and its frame | `GET /entities/N/journal/history?from=&to=` |
| who is that unit in the dump? | every entity-typed field is written as its NETWORK id (`"HeldBy": 1008`); `references` lists what was replaced (the local handle → id); the brain readout's contacts too |
| the next frame this unit changed | `seek {"next":{"entity":N,"component":"VehicleState"}}` (or no component: any) |
| one frame on / back | `POST /replay/advance-frames {"count":1}` / `seek {"frames":-1}` — by frame INDEX, whatever time lies between frames |
| run until something happens | `POST /breakpoints {condition, filterNetworkId}` → `POST /replay/advance-frames {"count":100000}` — stops ON the first frame it holds (`stoppedByBreakpoint`, `frame`) · or `POST /sim/play` → poll `GET /breakpoints/hits` |
| stop when his mind changes | `POST /entities/N/journal/break {}` → play |
| what changed between two moments | `/diff/capture` → seek → `/diff/compare` |
| the timeline's events | `GET /timeline/lanes` · `GET /timeline/events` · `seek {"next":{"lane":"<id>"}}` |

## 4. The traps

| ⛔ trap | ⭐ do |
|---|---|
| the dump is `Components` (PascalCase) | ⛔ a lowercase `components` reads like an empty unit |
| a POST with no body answers **411** (an HTML page) | `-d ''` or `-d '{}'` — no route needs a body; it is the HTTP server's rule |
| `ComponentType` unknown | an error, never an empty result; use the name (`"Custody"`) or the full name |
| a `search` hit list is **truncated** | read `count` / `truncated`; raise `limit`, or narrow with `networkId` |
| a reference that stays a handle (`"[31, v2]"`) | it has no network id (a route, a child, a gone unit) — `references` maps it to `null` |
| `/sim/step` in a replay | it steps sim TIME (ticks), not frames — a tick can span several recorded frames (a live run ticks at 60 Hz — a headless one too since CE-3940; a replay faster than 1× still applies several per tick). ⭐ Frames: `/replay/advance-frames` |
| `simSeconds` vs `atSeconds` | `atSeconds` = wall after the exercise's start; `simSeconds` = the run's own clock (a pause stretches wall, not sim). Seek by `atSimSeconds` to land on the run's clock |
| delete a breakpoint ≠ resume | `POST /breakpoints/continue` or `/sim/play` |
| breakpoints on a cluster node | ✅ (CE-13431, G9 closed `2027-01-01`) on the CGF perspective (`POST /perspective {"name":"Scenario"}`): `POST /breakpoints`, `journal/break`, `GET /breakpoints/hits`, `/breakpoints/continue` drive the node's own manager; a hit freezes the whole cluster (ruling 62). ⚠ A perspective whose node has no brain (SimHost, IG) still answers `NOT_SUPPORTED_HERE` — switch to `Scenario` |
| a recording made BEFORE CE-3939 (`2026-12-31`) | ⚠ a seek into its first keyframe interval can restore a managed component present-but-null (a replica door's key) — re-record it |
| which run is this? | ⭐ read `Timestamp` in the recording's `.meta.json` and compare it with the run you were asked about BEFORE measuring (CE-13437: a handoff named the previous day's run) |
| `seek` answers before it lands | poll `GET /replay/status` until `simSeconds` is the time you asked for, then read |
| a recording of ANOTHER HROT (another checkout, another disk) | ⭐ `POST /replay {"path": …}` (CE-13467) — ⛔ do not copy it. Copy only when this machine cannot reach the folder: then into `data/nodes/node-1/exercises/<id>/` with its `.meta.json`; `GET /exercises` lists it (`"source": "disk"`), `/replay {exerciseId}` opens it ~5 s later (CE-13440) |
| a recording still RUNNING | `{"path": …}` opens what is there now; open it again for what came after |
| an unfiltered `search` | ✅ every hit names its unit, read at the hit's frame (CE-13440) ⇒ one search for all units, no `networkId` needed. `null` = that entity has no network id (a route, a child). ⚠ raise `limit` (default 200) |
| one node's view | every node replays ITS OWN recording; the editor reads its own. A cluster (`--mode all`): `POST /perspective {"name":…}` picks the node every route reads and advances — ask the node that owned the unit |

## 5. What it cannot do (yet)

⭐ Anything the run never wrote into a component is not in the recording: a value computed and thrown away inside one tick (a candidate an
EQS query rejected, a score a utility decision did not pick) shows only where the behaviour keeps it in its own state or in the brain journal.
⇒ when an analysis needs it, the fix is to KEEP it in the behaviour's state (it is then recorded and searchable), ⛔ not a log line.
