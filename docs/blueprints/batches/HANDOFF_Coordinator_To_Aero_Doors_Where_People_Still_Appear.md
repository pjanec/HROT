<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the row
related-designs:
  - docs/designs/vehicle-appearance/DESIGN_Vehicle_Appearance_State.md — §6h the door crossings (drone's)
  - docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md — the incidents that use them
-->
# HANDOFF — coordinator → aero: use the doors where people still appear beside a vehicle — CE-13419 (`2027-01-01`)

Dispatched at `<DISPATCH>`. Your scope is FROZEN at that sha. ⭐ Start: **now** (you are idle — thank you for CE-13416).
🔒 User: *"panicked drivers going out of sumo vehicle that has herd some combat or was attacked can now open vehicle door. medics can go from abulance from the side door, same for police etc."*

| step | what | done when |
|---|---|---|
| ① | a SUMO car that is HIT becomes our car and its driver is CREATED 1.8 m beside it (`TrafficPanic.cs:244` `DriverOffsetMetres`, `RequestCar`) ⇒ create him SEATED and let him get out by the driver's door (`BoardingDoors.TryExit`), then flee | a rail red without it; a traffic-panic scenario row: nobody appears out of nothing beside a car |
| ② | a car stopped right at a firefight (K4: a shot / blast it heard) — its driver gets out by his door and runs away from the shots. ⚠ Measure first what SUMO already does with K4 (from the recording, R-4475); only cars close enough to be in danger | realism row: a driver under fire leaves by his door and runs away from the shots |
| ③ | crews: the ambulance's by its CAB side doors (drone's CE-13418 step ① gives them), the patient by the rear; the police by their seats' doors. Check EVERY crew exit of a door-equipped type goes through `Embarkation` StepOut → `TryExit` (`Embarkation.cs:428`) and none is placed beside the hull | `ir-incident-medics`, the showcases |

⭐ Gates: the parallel checks, smoke. ⭐ Neighbour: drone CE-13418 (the TKB data, door ids) — ⛔ do not change `BoardingDoors` / `OpeningDto`; ask through me. ⭐ Rows: [NOTE_Coordinator_To_Aero_What_Others_Do.md](NOTE_Coordinator_To_Aero_What_Others_Do.md). Mark `🟡 BUILDING` + push first. ⛔ No submarines.
