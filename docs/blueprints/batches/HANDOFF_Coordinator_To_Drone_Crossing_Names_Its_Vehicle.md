<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the row
related-designs:
  - docs/designs/vehicle-appearance/DESIGN_Vehicle_Appearance_State.md — §6h the door crossings (yours)
-->
# HANDOFF — coordinator → drone: the door crossing names its vehicle on the wire — CE-13433 (`2027-01-01`)

Dispatched at `5ce87fbd09`. Your scope is FROZEN at that sha. ⭐ Start: **after T119 (CE-13430)**. From [unreal-ig's note](NOTE_UnrealIg_To_Coordinator_Boarding_Wired_And_VAB_Mephisto.md): the IG now plays the boarding clips from the wire (U-89), but the crossing does not say which vehicle.

| row | what | done when |
|---|---|---|
| **CE-13433** | `LinkTraversal.Vehicle` exists (`LinkTraversal.cs:40`) but is not on the wire; and on getting OUT `Embarkation.Leave` runs at the crossing's START (`EmbarkedStateSystem.cs:95-99`), so the seat vehicle is gone for the whole exit. ⇒ carry the crossing's vehicle (network id) with the person's link fields, beside `OpeningIdPlus1` / `Side`; tell me the field name for the gateway (its ask: `LinkVehicleId`, gateway note `d3648c0`) | a rail — in AND out, the crossing sample names the vehicle; `wire-id-check.py`; `lc-car-doors` green |

⭐ Rows: [NOTE_Coordinator_To_Drone_What_Others_Do.md](NOTE_Coordinator_To_Drone_What_Others_Do.md). Mark `🟡 BUILDING` + push first. ⛔ No submarines.
