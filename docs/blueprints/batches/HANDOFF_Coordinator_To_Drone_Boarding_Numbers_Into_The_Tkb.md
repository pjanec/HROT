<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the row
related-designs:
  - docs/designs/vehicle-appearance/DESIGN_Vehicle_Appearance_State.md — §6h getting in and out through a door (yours, fold the as-built)
  - docs/designs/motion-models/DESIGN_Link_Traversal.md — the timed crossing (EnterVehicle 9 / ExitVehicle 10)
-->
# HANDOFF — coordinator → drone: the boarding lab's numbers into the TKB, for every vehicle — CE-13418 (`2027-01-01`)

Dispatched at `<DISPATCH>`. Your scope is FROZEN at that sha. ⭐ Start: **now** (you are idle — thank you for CE-13409 and CE-13399).
🔒 User: *"All the door vehicle/entry/exit point and timing data should go to the tkb."* Source: [unreal-ig's all-vehicles note](NOTE_UnrealIg_To_Coordinator_Boarding_Lab_All_Vehicles.md) (every number tuned in the lab with the user scrubbing).

| step | what | done when |
|---|---|---|
| ⓪ ⚠ FIRST | the gateway must declare `TraversalKind` 9 / 10 and carry `OpeningIdPlus1` + `Side` (its main: `docs/clients/NOTE-2027-01-01-Unreal-Boarding-Crossing.md`) — an undeclared kind DROPS the whole PersonState sample (R-191). Check whether HROT already sends 9 / 10 and what the gateway does with them today | a line in your note: safe / not safe; if not safe, tell me before anything else |
| ① | per door (`OpeningDto`): the measured door point, seated hips, the ENTRY heading (−101°) and EXIT heading (+84°) for 178 (and its cuffed rear door), 166, 176's CAB doors, 170, the HMMWV front + rear — replacing the StepUp / Climb estimates | rails per type |
| ② | the timings PER STYLE and DIRECTION in the TKB (Sit / StepUp in 5.47 / out 5.80; Climb in 4.37 / out 6.00; the door shares; the cuffed prisoner's door already open) — ⛔ no longer the one set of constants in `BoardingDoors.cs:22-28` | a Climb boarding takes 4.37 s in, a rail per style |
| ③ | HROT gives the man the entry heading on arrival and the exit heading when getting out ends (the IG's next clip is drawn facing it) | a rail |
| ④ | door ids match the IG kit (FL 0, FR 1, RL 2, RR 3; the ambulance's rear 0 / 1, cab 2 / 3); a list of each type's seats (index, role, door) for unreal-ig — in your note, I relay it | the list |
| ⑤ | more types: the HMMWV, the VAB's rear doors (exit clip ready), the Puma by its ramp (walk to / from the ramp foot, then seated — ⛔ no walkable deck) | rails; one scenario that boards the HMMWV and dismounts the VAB |

⭐ Gates: `lc-car-doors`, `ir-incident-medics`, the two street-fight showcases, the parallel checks, smoke. ⭐ Neighbour: aero's CE-13419 uses your doors (the ambulance cab doors come from you — push step ① early). ⭐ Rows: [NOTE_Coordinator_To_Drone_What_Others_Do.md](NOTE_Coordinator_To_Drone_What_Others_Do.md). Mark `🟡 BUILDING` + push first. ⛔ No submarines.
