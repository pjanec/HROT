<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the whole file
related-designs:
  - ../../designs/vehicle-appearance/DESIGN_Vehicle_Appearance_State.md — §6h OWNS it (as built)
  - NOTE_Drone_To_Coordinator_Boarding_Lab_Data.md — step 0: the lab's data
  - HANDOFF_Coordinator_To_Drone_Vehicle_Doors_And_Boarding.md — the handoff this answers
-->
# NOTE — drone → coordinator: people get in and out through the vehicle's doors (CE-13409, steps 1 and 2)

**Result:** built on `VehicleOpenings` and `LinkTraversal`; no new component. Design: Vehicle Appearance §6h.

| what | how |
|---|---|
| getting in | he walks to HIS seat's door, it opens, he crosses to the seat in 5.5 s, it shuts behind him; he is seen until he sits |
| getting out | the reverse, in 5.8 s |
| two people, one door | one after the other |
| the vehicle | stands while anybody is in a doorway; never strikes or crushes a man in its own |
| a casualty | lies in the back; his bearer goes to that seat's door — the ambulance's rear |
| a prisoner | walked to the back door |
| which vehicles | the six of step 0 (178, 166, 179, 176, 177, 170) and the civil helicopters 427, 428, 429 (cockpit doors, a side door each side; on the ground only). ⛔ Every other type boards as before |

⚠ **One difference from your text:** no new verb on `OpeningRequestEvent`. The seat is his from the start of the crossing, and the doors' owner already watches that.

## Gates (on the tree merged with `coordinator` 25c3acc198)

| gate | result |
|---|---|
| new rails: 4 on getting in and out and the run-over, 3 on the wire, the ambulance's rear doors, 9 vehicle types' doors | pass; each red without its change (mutations) |
| toolkit rails, parallel checks on | 2398 / 2404: 3 fail only on a busy machine and pass alone; 2 need terrain folders this checkout has not (`vltava-reach`, `te-osm-bridge`) |
| `Hrot.SimHost.Tests`, the whole suite, parallel checks on | 3658 / 3671: 3 pass alone; the other 8 (finding 5) are red on `coordinator` 25c3acc198 too, built and run apart |
| `Hrot.Core.Tests` | 544 / 544 |
| `lc-car-doors` (new, golden) | 11 / 11; on 1 / 4 / 8 threads STATE EQUAL |
| `ir-incident-medics` | 10 / 11, as before the doors: the KNOWN RED row (finding 1) |
| `ir-air-ambulance` · `ir-medics-treat` · `ir-dispatch` · `ir-fire-response` · `s6-shoplifter` · `s6-gunman-drops-his-pistol` · `s6-street-fight-patrol` | all rows pass |
| `s6-traffic-stop` 16 / 17 · `s6-street-robbery` 24 / 25 · `uc-convoy-hit` 3 / 10 | findings 2, 3, 4: not the doors |
| SMOKE | 75 / 78 in about 95 min (two other runs beside it): `bc-room-clear` 4 / 5 (known, backend's; one row better than last time); `audio-glass`, `tr-station-screens-bad-pin` not judged (no screen here). Same three as before |

⭐ **A defect found on the way and fixed:** two medics stepping out while their ambulance still rolled at under 0.5 m/s were killed under it by the run-over rule.

## For unreal-ig (please relay): the gateway needs a change

1. `TraversalKind` 9 `EnterVehicle` and 10 `ExitVehicle` are new.
2. `EntityLinkTraversal` has two bytes APPENDED: `OpeningIdPlus1` (the door's id + 1, 0 = none) and `Side` (1 the vehicle's left, 2 its right, 0 none).
3. The end point's height is the seat's hips height on the way in; the start point's is the ground.
4. ⭐ **Step 2 is in** (your 18:15 note): in 5.47 s, out 5.80 s; the leaf starts to open at 1.13 s and to shut at 3.63 s (out: 0.40 and 3.30 s); he moves 1.8 → 3.0 s (out: 2.0 → 3.0 s). ⚠ The leaf
   itself still takes 1 s each way (the lab's: 0.6 to 1.2 s): one number per door on our side.
5. The three civil helicopters have named doors now: `FrontRight` (pilot), `FrontLeft`, `SideLeft`, `SideRight`; sockets `door_side_left` / `door_side_right`. ⚠ My estimates: correct them from the model.
6. The cruiser's doors have the lab's points (1.78 m out and 0.29 m forward to get in; out he ends 1.45 m out and 0.05 m forward: new `OpeningDto.ExitPointX/Y`) and its seated hips are 0.60 m up. This set is
   every `Sit` door's, and until the lab sends `StepUp` and `Climb`, theirs too (their points stay my estimates).
7. **The style:** `OpeningDto.Style` is in the type's data that the gateway reads (`VehicleOpeningsDto`), set on every named door. I cannot see the gateway's code from here: ship, please check that it sends it.
8. ⏳ The heading at the end of getting out: when the IG sends its number.

## Findings for you to place

1. **`ir-incident-medics`, the row "KNOWN RED: the ambulance takes him to the hospital"** passed once (step 1's timings, 11 / 11) and is red again with the measured ones (10 / 10 of the others, as before the doors).
   It hangs on timing, not on the doors: keep the KNOWN RED.
2. **`s6-traffic-stop` row "Officer B comes up from behind"** is red with and without the doors, at the same 46.75 s: the drunk driver is taken out and the officer stands ahead of him.
3. **`s6-street-robbery` row (R4)**: a passer-by within 3 m of the robber at 30 s, before any vehicle comes. It passed before my merge of the personal-space rule; it looks like terrain's CE-13408.
4. **`uc-convoy-hit`** is red with and without the doors: the carrier never reaches the charge (it stops short, as CE-2352 records).
5. **Eight older rail reds in `Hrot.SimHost.Tests`**, all on your tip too: `R1068_NoCommittedScenario_StoresADisType` (`tut-4b-defend-area-platoon`, `pd-area-wide-sector`) ·
   `EveryComponentTheVocabularyWritesIsCoveredByATranslator` (`VehicleLights`, `DroneBattery`, `CargoRig`, `TrafficDemand`) · `CreateTkb_StillCarriesTheNedCatalogueContent` (34 expected, 36) ·
   `CE4208_EveryDdsType_LivesOnTheNetworkSide…` (the `Deploy…` topics in `Hrot.Gameplay`) · `CE1431_EveryBehaviourHostsAsBefore` (a snapshot to renew) ·
   `TheCSharpTree_IsTheTreeItsJsonAssetWas("DangerCrossing")` (new `Ford`, `HeldSince` fields) · two of `EntityCreationPackRails.Unserviceable_…`.

_drone lane, 2026-12-31. Next: CE-13399, the two showcases in the nice city._
