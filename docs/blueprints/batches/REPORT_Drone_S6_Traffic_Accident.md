<!--STATUS
state: LIVE
updated: 2026-12-31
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
| **CE-15050** | a scenario with SUMO traffic did not repeat: a stepped step waited for the traffic job after the Input phase had read its results (`ModuleHostKernel`; aero saw it). ⇒ every result above this line was one draw of a race |
| **CE-15051** | the medic laid the hurt man down a step too far from the ambulance and stood there 100 s; he now walks back and seats him |
| *(in CE-13364)* | the ambulance's last stretch at an accident is driven straight to its stand, not along the street (CE-18116 took it past the wrecks into a side street); its crew get out where it first stands beside the crash |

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
| golden | ✅ captured `2026-12-31` on the merged tree (ship's CE-18117, aero's CE-18118 / CE-13370, tutorial's CE-13369 in); 21 / 21; treated 83 s, aboard 122 s, hospital 176 s |
| `stepped-hash.py --verify ir-traffic-accident --threads 1,4` and `1,8` | ✅ STATE EQUAL (0 types differ); all four runs pass and match the golden |
| the related scenarios: `ir-traffic-accident-fire` 15, `ir-dispatch` 10, `ir-command-handover` 10, `ir-station-run` 5, `ir-priority-run` 4, `ir-staging` 6, `ir-incident-fire` 9, `ir-police-cordon` 12, `vv-car-rams-truck` 4, `pl-witness` 8 | ✅ all pass (run just before the last coordinator merge). ⛔ `ir-incident-medics` red: tutorial's CE-13371 |
| after the last coordinator merge (`f60e188d96`): both accident scenarios again; SimHost incident / civilian / squad rails and the toolkit's vehicle / civilian rails with the parallel checks | ✅ 21 / 21 (golden same), 15 / 15; 742 / 742, 623 / 623 |
| **SMOKE** `OUT=artifacts/smoke-final scripts/smoke-run.sh`, tree `2c01b86274`, 73 min | **75 / 78**, 0 VOID. ⛔ `bc-room-clear` 4 / 5: ship reported it before (its outcome row). ⚠ `audio-glass`, `tr-station-screens-bad-pin`: no result. They open a window, and this VM's software OpenGL dies (`dmesg`: `llvmpipe` invalid opcode, exit 132); both passed in earlier smokes. The other software driver (`GALLIUM_DRIVER=softpipe`) runs them but needs over 4 s a frame: not finished, so NOT judged tonight |
| `tracker-counts.py --check` · `rulings-check.py` · `wire-id-check.py` | ✅ · 918 / 918 · ✅ |
| ids allocated | CE-15044 … CE-15051; component id 508 (`LaneClosure`) |

## Left open

| | |
|---|---|
| **CE-15047** (→ behaviors) | onlookers gather IN the road and hold the oncoming lane |
| **CE-15048** (→ backend) | a cordon or a closed lane does not reach a split cluster's traffic node (read from the code, not run) |
| the wrecks stay | no tow truck: the police direct the traffic for good |
| "trapped" | the collision rules trap nobody; a medic gets anyone out in 6 s |
| the pickup's driver | walking wounded: treated, not taken (CE-13361, backend) |
| a small oddity | the second medic tries to LIFT the pickup's driver, who can walk; refused, he gives up after about 20 s. It holds nothing up. Not fixed |
| `PlaceRequestSystemTests.TheSteadyState_AllocatesNothing` | failed once in 552 beside other tests, passed on the same binaries: intermittent, not mine |
