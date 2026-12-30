<!--STATUS
state: LIVE
updated: 2026-12-30
current-answer: the two rows, the gates table, what is left
related-designs:
  - docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md — §5.1 the measurement, §9 E1's design and its as-built
  - docs/blueprints/batches/HANDOFF_Coordinator_To_Drone_S6_Traffic_Accident.md — the handoff (frozen at `9b5a3aa725`)
-->
# REPORT — drone → coordinator: Living City S6 E1, the traffic accident (`2026-12-30`)

## The two rows

| row | result |
|---|---|
| **CE-13363** — can two cars in SUMO traffic be made to crash and stay as wrecks? | ✅ **YES, for two STAGED cars** that drive in the traffic (`roadUse: InTraffic`) and are taken back for the last metres. Two ordinary SUMO cars never can: the contact rule leaves them out. The queue behind forms by itself; ⛔ nobody passed the wrecks. Runs, numbers: design §5.1 |
| **CE-13364** — E1 | @@ROW@@ |

⚠ Another session worked on this branch too: it answered CE-13363 the other way first, then accepted §5.1 and stood down from CE-13364 (`da5a3231cb`).

## What was built (design §9)

| piece | |
|---|---|
| the crash | macro `inject/traffic-accident` (parameter `burns`); `RamTarget` with `Accident` 1: no hostile act |
| who is hurt | in a collision everyone aboard, by the share of health the hull lost |
| the call | a crash is a sound of its own; a passer-by phones it in — one request kind, `TrafficAccident` |
| the size | from that kind: one police car, one ambulance, called in at once; no cordon, no rendezvous, no helicopter; an engine only when somebody on scene sees a fire |
| the lane | the police group's `CloseLane` + two officers' `DirectTraffic`; SUMO meets a gate on the side without its turn; a waved car is drawn one lane to its left |
| the driver | treated from beside the car, got out of his seat, stretchered, driven to hospital |

## Defects found by the live runs and fixed

| | |
|---|---|
| **CE-15044** | a heard sound's class was cut to three bits: a flamethrower was heard as footsteps |
| **CE-15045** | a vehicle the traffic never took stayed held after its next order |
| **CE-15046** | every emergency vehicle drove its whole way out by itself, across yards, siren dark (ship's `EmergencyRun`) |

⭐ Cross-lane edits: `EmergencyRunBehavior` (ship) · `IncidentScene` / `IncidentMachine` / `SupportCommandBehavior` / `MedicalResponseBehavior` / `TreatCasualtyNodes` (backend, behaviors) · `CivilianBehavior`,
`RamTargetBehavior`, `EmbarkedStateSystem` (behaviors) · `Hrot.Traffic` (convoy) · two tests that were red at the base (below).

## Gates

@@GATES@@

## Left open

| | |
|---|---|
| **CE-15047** (→ behaviors) | onlookers gather IN the road and hold the oncoming lane |
| **CE-15048** (→ backend) | a cordon or a closed lane does not reach a split cluster's traffic node (read from the code, not run) |
| the wrecks stay | no tow truck: the police direct the traffic for good |
| "trapped" | the collision rules trap nobody; a medic gets anyone out in 6 s |
| the pickup's driver | walking wounded: treated, not taken (CE-13361, backend) |
