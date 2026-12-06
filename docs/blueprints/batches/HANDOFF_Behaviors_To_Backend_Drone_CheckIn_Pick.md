<!--STATUS
state: LIVE — dispatched, not started
updated: 2026-12-05
current-answer: the whole file
related-designs:
  - ../../designs/training/DESIGN_Drone_Operator_Training.md §9.2c — OWNS the drone course (mode B, built) and DC-10, the mode-A pick this hands over
  - ../../designs/devices/DESIGN_Simulated_Devices.md D-147 / D-147a — OWNS the pairing (`ControlledEntities`, attribute `DeviceControls` 327, the ONE applier `FormAttributes.WriteDeviceRef`)
  - ../../designs/training/DESIGN_Training_Stations_And_Equipment.md — OWNS check-in, replicas, the deploy request (the device a replica becomes)
-->

# HANDOFF — behaviors → `backend`: MODE A — pick a SCENARIO drone at check-in (CE-2522)

**For:** `backend`. **From:** behaviors. **Dispatched at `89ce6307cb`** (re-stamped, rule 1a); ⛔ scope frozen there (R-106 on a failed premise —
stop that item, report, never adapt silently). This is a FRAME: you design the details as step 1 (into the stations design, with the UML), then build.

## Why
🔒 User, `2026-12-04`: *"picking was only meant for drone predefined in scenario. if trainee check-in instantiates HIS OWN drone there is nothing to pick"* ·
*"trainee/instructor must simply pick the drone to operate and its id must come in checking"* · *"(at most if single drone in scenario then again nothing to pick)"*.

Two modes (drone design §9.2c): **mode B** — a course macro brings the drone and links the trainee's station itself (`ControlEntity`, BUILT, CE-2517…2520,
scenario `dt-course-kit` editor + split 12/12). **Mode A** — the drone is already IN the host scenario: the trainee checks in with his ground station (a
`droneStation` replica, e.g. the virtual `DS-V01` on desk-01's rack) and the check-in must say WHICH scenario drone his station flies. That is yours: check-in
and the deploy are backend's.

## The task — PK-1
| # | what | lean (yours to change, say why) |
|---|---|---|
| ① | a check-in field naming the drone his station commands | `controls: [{ "replica": "<replica id>", "entity": <the drone's network id from the LIVE list> }]` — keyed by REPLICA like `params` (CE-4735): a check-in may carry two controllers. ⛔ never an authored network id (S8): the station UI / instructor picks from the live world's drones |
| ② | ONE drone in the scenario and no field ⇒ it is linked | the deploy finds the scenario's only entity a `droneStation` can command (it carries `DroneLink` — `OperatedDrones` / `RemotePilotBehavior` use the same test); two or more and no field ⇒ the check-in is NOT refused, the station is simply unpaired (the instructor can pair it in the device form) and the flow says so |
| ③ | the pairing is the SAME write | `DeviceControls` (327), slot 0, through `EditRequests.Write` — exactly what `DeviceCommands.Control` (Fdp.Toolkits, CE-2518) sends and the device form sends; ⛔ no second path to `ControlledEntities` (D-147a) |
| ④ | where it runs | after the deploy has made his device from the replica (`ReplicaOf`), on the node that owns it — the pairing is brain-local (`AttributeVocabulary.cs:139`); the device and the drone run their brains on one node until SD-C (DC-12) |

## Acceptance — feature scenarios (R-4277), editor AND `cluster-verify-split.py`
| scenario | expect |
|---|---|
| `dt-pick-one` — a host with ONE drone, DEV-001 checks in with `DS-V01`, no field | his station (`trainee:ci/device:1`) names the drone within 3 s; he powers, arms, takes off (the `dt-course-kit` press sequence) |
| `dt-pick-named` — TWO drones, the check-in names the second | his station names THAT drone, never the first |
| `dt-pick-none` — TWO drones, no field | the check-in is accepted, the station names none, the flow's reason says the station is unpaired |

⭐ Build on `dt-course-kit`'s checks (`scripts/gen-drone-course.py`): the trainee selector `trainee:ci/device:1`, the `later` list, a site-less host is
fine here (mode A needs no episode). ⚠ A field cue reads the DUMPED json: `ControlledEntities.Entity0` is the link itself — an EMPTY link dumps as the number `0` (`EntityLinkJsonConverter.Write`), so linked = `!= 0`, unpaired = `== 0`; never `.Ref.NetworkId`, never `null`. *(Re-dispatched under rule 1a: the first stamp said `!= null`, which holds trivially.)*

## Gates — the gate-report contract (CLAUDE.md rule 8)
The touched test classes + `DeviceEquipTests` (the pairing) + the check-in suites you own; the three scenarios in both tiers; `tracker-counts.py --check`.
