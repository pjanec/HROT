<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the whole file
related-designs:
  - ../../designs/vehicle-appearance/DESIGN_Vehicle_Appearance_State.md — §6h OWNS it (as built)
  - NOTE_Drone_To_Coordinator_Boarding_Lab_Data.md — step 0: the lab's data
  - HANDOFF_Coordinator_To_Drone_Vehicle_Doors_And_Boarding.md — the handoff this answers
-->
# NOTE — drone → coordinator: people get in and out through the vehicle's doors (CE-13409, step 1)

**Result:** built on `VehicleOpenings` and `LinkTraversal`; no new component. Design: Vehicle Appearance §6h.

| what | how |
|---|---|
| getting in | he walks to HIS seat's door, it opens, he crosses to the seat in 5 s, it shuts behind him; he is seen until he sits |
| getting out | the reverse, in 4.5 s |
| two people, one door | one after the other |
| the vehicle | stands while anybody is in a doorway; never strikes or crushes a man in its own |
| a casualty | lies in the back; his bearer goes to that seat's door — the ambulance's rear |
| a prisoner | walked to the back door |
| which vehicles | the six of step 0 (178, 166, 179, 176, 177, 170) and the civil helicopters 427, 428, 429 (cockpit doors, a side door each side; on the ground only). ⛔ Every other type boards as before |

⚠ **One difference from your text:** no new verb on `OpeningRequestEvent`. The seat is his from the start of the crossing, and the doors' owner already watches that.

@@GATES@@

## For unreal-ig (please relay): the gateway needs a change

1. `TraversalKind` 9 `EnterVehicle` and 10 `ExitVehicle` are new.
2. `EntityLinkTraversal` has two bytes APPENDED: `OpeningIdPlus1` (the door's id + 1, 0 = none) and `Side` (1 the vehicle's left, 2 its right, 0 none).
3. The end point's height is the seat's hips height on the way in; the start point's is the ground.
4. The leaf opens 0.5 s into getting in and shuts 3 s into it; out: 0.45 s and 2.6 s. `VehicleOpenings` carries it as always.
5. The three civil helicopters have named doors now: `FrontRight` (pilot), `FrontLeft`, `SideLeft`, `SideRight`; sockets `door_side_left` / `door_side_right`. ⚠ My estimates: correct them from the model.
6. ⏳ Step 2 (the lab's own timed points) waits for the lab's data.

## Findings for you to place

1. **`ir-incident-medics` passes 11 / 11, its two "KNOWN RED" rows included.** The scenario's owner may drop the "KNOWN RED" from their names.
2. **`s6-traffic-stop` row "Officer B comes up from behind"** is red with and without the doors, at the same 46.75 s: the drunk driver is taken out and the officer stands ahead of him.
3. **`s6-street-robbery` row (R4)**: a passer-by within 3 m of the robber at 30 s, before any vehicle comes. It passed before my merge of the personal-space rule; it looks like terrain's CE-13408.
4. **`uc-convoy-hit`** is red with and without the doors: the carrier never reaches the charge (it stops short, as CE-2352 records).
5. Two older rail reds in `Hrot.SimHost.Tests`: `R1068_NoCommittedScenario_StoresADisType` (`tut-4b-defend-area-platoon`, `pd-area-wide-sector` store a DIS) and
   `EveryComponentTheVocabularyWritesIsCoveredByATranslator` (`VehicleLights`, `DroneBattery`, `CargoRig`, `TrafficDemand`).

_drone lane, 2026-12-31. Next: CE-13399, the two showcases in the nice city._
