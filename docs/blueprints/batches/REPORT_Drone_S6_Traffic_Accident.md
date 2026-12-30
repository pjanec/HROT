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
| **CE-13364** — E1 | ✅ **BUILT.** `ir-traffic-accident` **21 / 21**, `ir-traffic-accident-fire` **15 / 15** |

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
| **CE-15046** | every emergency vehicle drove its whole way out by itself, across yards, siren dark (ship's `EmergencyRun`) — ✅ fixed for every incident: no road through a major incident's inner 50 m from the call; the police car stays on its stand |
| **CE-15049** | a witness who panicked or hid never phoned it in |

⭐ Cross-lane edits: `EmergencyRunBehavior` (ship) · `IncidentScene` / `IncidentMachine` / `SupportCommandBehavior` / `MedicalResponseBehavior` / `TreatCasualtyNodes` (backend, behaviors) · `CivilianBehavior`,
`RamTargetBehavior`, `EmbarkedStateSystem` (behaviors) · `Hrot.Traffic` (convoy) · two tests that were red at the base (below).

## Gates

Base `9b5a3aa725`; coordinator, behaviors, backend merged. `--no-build` after one build of each TEST project.

| gate | result |
|---|---|
| `scripts/scenario-regression.sh ir-traffic-accident` | ✅ 21 / 21 |
| `scripts/scenario-regression.sh ir-traffic-accident-fire` | ✅ 15 / 15 |
| `Hrot.SimHost.Tests`, the touched classes (SquadManeuver, CivilianHsm, EmergencyRun, TreatCasualty, RamTarget, BehaviorParamsValidation, ParallelBrains, the catalogues …) | 716 / 717; the red: the type count (34, CE-13351's policeman) — red at the base, corrected here. `R8300_…` was red at the base too (no sample for a byte field), corrected |
| the same new rails under `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1 HROT_WORLD_GUARD=1` | ✅ 213 / 213 |
| `Hrot.Traffic.Tests`, whole | ✅ 118 / 118 |
| `Fdp.Toolkits.Tests`, whole | 7049 / 7075, 24 red, 2 skipped: the type-convention rails (CE-13278's group), two component-id collisions of test types, `ReplayBrowser` / `NavalLayer` / one duplicate scenario name. ⚠ Six lines of the convention rails were MINE (the two new orders' fields) and are fixed; the rest name nothing of this batch |
| red-proofs | 17 mutations over the new rules, each reds its own rail |
| golden | ⏳ being captured |
| the emergency-run scenarios (`ir-dispatch`, `ir-command-handover`, `ir-station-run`, `ir-priority-run`, `ir-staging`, `ir-incident-fire`) + `vv-car-rams-truck`, `pl-witness` | ⏳ running |
| **SMOKE** `scripts/scenario-regression.sh --smoke` | ⏳ running |
| `tracker-counts.py --check` · `rulings-check.py` · `wire-id-check.py` | ✅ · 918 / 918 · ✅ |
| ids allocated | CE-15044 … CE-15048; component id 508 (`LaneClosure`) |

## Left open

| | |
|---|---|
| **CE-15047** (→ behaviors) | onlookers gather IN the road and hold the oncoming lane |
| **CE-15048** (→ backend) | a cordon or a closed lane does not reach a split cluster's traffic node (read from the code, not run) |
| the wrecks stay | no tow truck: the police direct the traffic for good |
| "trapped" | the collision rules trap nobody; a medic gets anyone out in 6 s |
| the pickup's driver | walking wounded: treated, not taken (CE-13361, backend) |
